using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using System.Buffers;
using Debug = ProjectRimFactory.Common.Debug;

namespace ProjectRimFactory.AutoMachineTool
{
    public enum DirectionPriority
    {
        VeryHigh = 4,
        High = 3,
        Normal = 2,
        Low = 1
    }

    public static class DirectionPriorityExtension
    {
        public static string ToText(this DirectionPriority pri)
        {
            return ("PRF.AutoMachineTool.Conveyor.DirectionPriority." + pri).Translate();
        }
    }
    /// <summary>
    /// Conveyor Belts
    /// </summary>
    /// <designNotes>
    /// Conveyor belts move an unspawned item from their position to
    ///   an adjacent one.  When their work is finished, the item is
    ///   placed.
    /// Important note: If the item is ever spawned, it needs to be
    ///   either placed immediately, or despanwed before Placing()
    ///   happens - the products[] (from whence items are placed)
    ///   is saved Deep, not Reference, and if the item is spawned,
    ///   it will already be saved by the map.  This creates a small
    ///   window in which a problem can occur.
    /// </designNotes>
    [StaticConstructorOnStartup]
    public class Building_BeltConveyor : Building_BaseMachine<Thing>, IBeltConveyorLinkable,
                     IThingHolder, IHideItem, IHideRightClickMenu
    {
        public Building_BeltConveyor()
        {
            thingOwnerInt = new ThingOwner_Conveyor(this);
            // this is a horrible bastardization of AutoMachineTool and
            //  RW's ThingOwner mechanism, made viable by C#'s list-by-
            //  reference mechanism.  It works great!
            Products = thingOwnerInt.InnerListForReading;
            // Conveyors are dumb. They just dump their stuff onto the ground when they end!
            obeysStorageFilters = false;
        }

        protected ThingOwner_Conveyor thingOwnerInt;
        // flag for Notify_ItemLost, to let it know it's okay
        //   that it lost an item and to not do anything.
        protected static bool usingThingOwnerInt;

        public static float supplyPower = 10f;
        protected bool stuck = false;
        private bool isEndOfLine = false; //todo: show window text explaining WhyTF it's outputting anything.

        // A few display constants:
        // how far towards the next belt to stop:
        protected readonly float stuckDrawPercent = 0.3f; // also slightly affects game logic
        // scale to draw items while on belts:
        //   Note: this is used if nothing is read from the ModExtension_Conveyors
        protected const float defaultCarriedItemScale = 0.75f;
        // additional height over the belt's True Center to draw:
        protected const float defaultCarriedItemDrawHeight = 0.15f;
        // and display variables
        protected float carriedItemDrawHeight = defaultCarriedItemDrawHeight;

        // Generally useful methods:
        protected ModExtension_Conveyor modExtension_Conveyor = null;

        // Generally important methods:
        protected virtual Rot4 OutputDirection => Rotation;
        // AutoMachineTool: Building_Base
        public override IntVec3 OutputCell() => Position + OutputDirection.FacingCell;

        internal virtual bool HoldsOutput(Thing item) =>
            OutputCell() == item.Position && CanSendToLevel(ConveyorLevel.Ground) && OutputBelt() == null;

        /**************** IPRF_Building ***************/
        public override Thing GetThingBy(Func<Thing, bool> optionalValidator = null)
        {
            // TODO: underground?  Mod Setting?
            if (IsUnderground || State == WorkingState.Ready || Products.Count == 0) return null;
            if ((optionalValidator == null || optionalValidator(Products[0])) && !StockReservations.Busy(Map, Products[0]))
            {
                State = WorkingState.Placing;
                Thing t = TakeCargo(Products[0]);
                working = null;
                ForceReady();
                return t;
            }
            return null;
        }

        /************* Conveyors IBeltConveyor ***********/
        public bool IsStuck => stuck;
        public bool IsUnderground => modExtension_Conveyor?.underground ?? false;

        public virtual bool IsEndOfLine
        {
            get => isEndOfLine;
            set
            {
                if (isEndOfLine && value == false)
                {
                    isEndOfLine = false;
                    if (working != null)
                    {
                        ForceStartWork(working, 1);
                    }
                    else
                    {
                        Reset();
                    }
                }
                else
                {
                    isEndOfLine = value;
                }
                // force redraw of graphic - links might have changed?
                if (Spawned) Map.mapDrawer.MapMeshDirty(Position,
                          MapMeshFlagDefOf.Buildings | MapMeshFlagDefOf.Things);
            }
        }
        // Note: it might be worth making link and unlink do something with a cached
        //   conveyor link; it will certainly be faster in some specific scenarios
        //   (underground belts going through a storehouse with DeepStorage or DSUs?)
        public virtual void Link(IBeltConveyorLinkable link) { }
        public virtual void Unlink(IBeltConveyorLinkable unlink) { }
        public virtual bool CanSendToLevel(ConveyorLevel level)
        {
            if (IsUnderground)
            {
                if (level == ConveyorLevel.Underground) return true;
            }
            else // on surface
                if (level == ConveyorLevel.Ground) return true;
            return false;
        }
        // Same for Conveyors:
        public virtual bool CanReceiveFromLevel(ConveyorLevel level) => CanSendToLevel(level);

        /********** IThingHolder ***********/
        public void GetChildHolders(List<IThingHolder> outChildren) => Enumerable.Empty<IThingHolder>();
        public ThingOwner GetDirectlyHeldThings() => thingOwnerInt;

        /********** Pawn Interactions ********/
        public bool HideRightClickMenus => !IsUnderground && State != WorkingState.Ready;
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (SupportsBatch && Faction == Faction.OfPlayer) yield return new BatchCommand(this);

            if (Products.NullOrEmpty()) yield break;
            var dropThing = Products[0];
            yield return new Command_Action
            {
                defaultLabel = "PRF_DropThing".Translate(dropThing.Label),
                defaultDesc = "PRF_DropFromConveyorDesc".Translate(),
                icon = (Texture2D)dropThing.Graphic.MatSingleFor(dropThing).mainTexture,
                action = delegate ()
                {
                    DropThing(dropThing);
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(dropThing);
                },
            };
        }

        private void DropThing(Thing t)
        {
            if (Products is null || !Products.Contains(t))
            {
                //TODO: translate
                Messages.Message("Error: Conveyor " + this + " does not have " + t.Label,
                    this, MessageTypeDefOf.RejectInput);
                return; // should never happen?
            }
            if (StockReservations.Busy(Map, t)) return;
            TakeCargo(t);
            Debug.Warning(Debug.Flag.Conveyors, "Conveyor " + this + " attempting to drop " + t);
            if (PlaceThingUtility.TryPlaceNear(t, Position, Map,
                      // no above-ground conveyors, impassable cells:
                      delegate (IntVec3 c)
                      {
                          if (c.Impassable(Map)) return false;
                          Debug.Message(Debug.Flag.Conveyors, "  validating " + c);
                          foreach (var jl in c.GetThingList(Map).OfType<IBeltConveyorLinkable>())
                          {
                              Debug.Message(Debug.Flag.Conveyors, "  but found " + jl);
                              if (!jl.IsUnderground)
                              {
                                  Debug.Message(Debug.Flag.Conveyors, "  which is above ground, failed");
                                  return false;
                              }
                          }
                          return true;
                      }))
            {
                // successfully placed
                working = null;
                Products.Remove(t);
                ForceReady();
            }
            else
            { // failed to place
                Messages.Message("PRF_CouldNotPlaceThing".Translate(t.Label),
                      this, MessageTypeDefOf.NegativeEvent);
                thingOwnerInt.TryAdd(t);
            }
        }
        // Only an external removal (for example a hopper taking the whole
        // stack) should wake an empty belt. A failed drop keeps its old work.
        private Thing TakeCargo(Thing item)
        {
            usingThingOwnerInt = true;
            try { return thingOwnerInt.Take(item); }
            finally { usingThingOwnerInt = false; }
        }

        public void Notify_LostItem(Thing item)
        {
            if ((item.holdingOwner != thingOwnerInt) && !thingOwnerInt.Any
                 && State != WorkingState.Ready // nothing happening
                 && !usingThingOwnerInt)
            {
                Debug.Warning(Debug.Flag.Conveyors, this + " was notified it has lost ----- " + item);
                stuck = false;
                if (Spawned) ForceReady();
            }
        }
        /********** RimWorld *********/
        /**********************
         * Saving and Loading
         * This should allow pulling in the data for
         * old versions of belts seamlessly! I hope.
         * The new version don't save items directly
         * but through the ThingOwner object.
         * Old versions saved directly.
         */
        protected override LookMode WorkingLookMode => LookMode.Reference;
        protected override LookMode ProductsLookMode => LookMode.Reference;

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(ref stuck, "isStuck", false);
            Scribe_Values.Look(ref supplyPower, "supplyPower", 10f);
            Scribe_Values.Look(ref isEndOfLine, "isEOL", false);
            Scribe_Values.Look(ref matchedSpeed, "rfeMatchedSpeed", 0f);
            var (mode, amount, timed, seconds) = batch;
            Scribe_Values.Look(ref mode, "rfeBatch", BeltBatch.Default.Mode);
            Scribe_Values.Look(ref amount, "rfeBatchAmount", BeltBatch.Default.Amount);
            Scribe_Values.Look(ref timed, "rfeBatchTimed", BeltBatch.Default.Timed);
            Scribe_Values.Look(ref seconds, "rfeBatchSeconds", BeltBatch.Default.Seconds);
            if (Scribe.mode == LoadSaveMode.LoadingVars) batch = BeltBatch.Load(mode, amount, timed, seconds);
            if (mode != BatchMode.PassThrough)
            {
                Scribe_Values.Look(ref batchTick, "rfeBatchTick", 0);
                Scribe_Values.Look(ref batchSent, "rfeBatchSent", false);
            }
            Scribe_Deep.Look(ref thingOwnerInt, "thingOwner", new object[] { this });
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                thingOwnerInt ??= new ThingOwner_Conveyor(this);
                Products = thingOwnerInt.InnerListForReading;
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            modExtension_Conveyor = def.GetModExtension<ModExtension_Conveyor>();
            if (!respawningAfterLoad) ConstructionTransition.Created(this, map);
            ShowProgressBar = false;
            foreach (var c in AllNearbyLinkables())
            {
                c.Link(this);
                Link(c);
            }
            // already set, but just in case:
            Products = thingOwnerInt.InnerListForReading;
            var component = PatchStorageUtil.GetPRFMapComponent(Map);
            component.NextBeltCache.Clear();
            FollowsNeighbors = BeltSpeeds.Follows(def);
            component.BeltSpeeds.Add(this);
            component.Belts.Add(this);
            InvalidateConnections(Map);
        }

        internal void TurnInPlace(Rot4 direction)
        {
            // Leave the cargo, reservations and scheduled work in place.
            Rotation = direction;
            var cache = PatchStorageUtil.GetPRFMapComponent(Map).NextBeltCache;
            cache.Remove(this);
            foreach (var link in AllNearbyLinkables())
            {
                if (link is Building_BeltConveyor neighbor) cache.Remove(neighbor);
                if (link is Building_BeltSplitter splitter) splitter.RefreshBeltDirection(this);
            }
            pickupWait = default;
            CalculateCarriedItemDrawHeight();
            Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Buildings | MapMeshFlagDefOf.Things);
            NortifyReceivable();
            NotifyAroundSender();
            InvalidateConnections(Map);
        }

        internal void InvalidateConnections(Map map)
        {
            var component = map.GetComponent<PRFMapComponent>();
            component.BeltSpeeds.Invalidate();
            if (IsUnderground || this is Building_BeltConveyorUGConnector)
                component.TunnelConnections.Invalidate();
        }

        // Zero until the first tick on a map. BeltSpeeds then sets it for turntables and wall belts.
        private float matchedSpeed;
        internal bool FollowsNeighbors { get; private set; }
        internal float OwnSpeed => base.WorkAmountPerTick;
        internal float Speed => WorkAmountPerTick;
        protected override float WorkAmountPerTick => matchedSpeed > 0 ? matchedSpeed : base.WorkAmountPerTick;

        // What the display knows about the stack. Kept here because the map mesh recreates its entries
        // after every nearby change of a building. A stack in motion must not notice that.
        internal CargoView Shown;
        internal int ArrivalTick { get; private set; } = -1;
        internal Rot4 ArrivedFrom { get; private set; } = Rot4.Invalid;
        internal float ArrivalSpeed { get; private set; }
        // Zero for a punctual handoff. After a late or early one the picture continues from where the stack was.
        internal float ArrivalAt { get; private set; }

        /// <summary>Cells per tick, including the ticks between the end of the job and the handoff.</summary>
        internal float Pace => 1f / CycleTicks(1);

        private void NoteArrival(Thing load, IPRF_Building giver)
        {
            // A turntable gives the stack to itself when it chooses another exit.
            if (giver == this) return;
            ArrivalTick = Find.TickManager.TicksGame;
            var source = giver as Building_BeltConveyor;
            bool rolls = source != null && Position.AdjacentToCardinal(source.Position);
            ArrivedFrom = rolls ? Rot4.FromIntVec3(Position - source.Position) : Rot4.Invalid;
            ArrivalSpeed = rolls ? source.Pace : 0;
            ArrivalAt = 0;
            if (!rolls || source.Shown.Item != load || source.Shown.Arrival != source.ArrivalTick) return;
            float elapsed = ArrivalTick - source.Shown.Start;
            ArrivalAt = Mathf.Clamp(source.Shown.Motion.At(elapsed) - 1, -.5f, stuckDrawPercent);
            ArrivalSpeed = source.Shown.Motion.SpeedAt(elapsed);
        }

        /// <summary>
        /// Whether the next belt will certainly still be occupied when this one tries to hand over its stack.
        /// The display then stops the stack early. The simulation notices the obstacle only at its next check.
        /// </summary>
        internal bool WillBeBlocked(Thing load)
        {
            if (Collecting) return true;
            if (stuck || State == WorkingState.Ready || OutputBelt() is not Building_BeltConveyor next ||
                next.IsEndOfLine) return false;
            if (next.Claimant is { } table && table != this) return true;
            if (next.State == WorkingState.Ready || next.HasRoomFor(load)) return false;
            if (next.stuck || next.Collecting) return true;
            int start = Find.TickManager.TicksGame - ElapsedWorkTicks, handoff = HandoffTick;
            // CheckWork runs one tick after the start and then every 30 ticks.
            for (int age = 1; State == WorkingState.Working && start + age < handoff; age += 30)
                if (TotalWorkAmount - age * WorkAmountPerTick < 1 - stuckDrawPercent)
                {
                    handoff = start + age;
                    break;
                }
            return next.HandoffTick > handoff;
        }

        /********* Batches **********/
        private BeltBatch batch = BeltBatch.Default;
        // The tick at which the last item joined the stack, and whether the stack may leave already.
        private int batchTick;
        private bool batchSent;

        /// <summary>Tunnels cannot show what they hold, and a turntable would block all of its exits.</summary>
        internal bool SupportsBatch => SupportsBatches(def) && !IsUnderground;
        internal static bool SupportsBatches(ThingDef def) => def.thingClass == typeof(Building_BeltConveyor);

        internal BeltBatch Batch
        {
            get => batch;
            set
            {
                if (batch == value || !SupportsBatch) return;
                batch = value;
                batchSent = false;
                batchTick = Find.TickManager.TicksGame;
                WakeBatch();
            }
        }

        private bool IsIncomplete(Thing load) => batch.Mode != BatchMode.PassThrough && !batchSent &&
            batch.Holds(load.stackCount, load.def.stackLimit, Find.TickManager.TicksGame - batchTick);

        /// <summary>The stack stays here until its batch is complete. This is not a blocked belt.</summary>
        internal bool Collecting => batch.Mode != BatchMode.PassThrough && State != WorkingState.Ready &&
            !IsEndOfLine && CarryingThing() is { } load && IsIncomplete(load);

        internal int BatchGoal(Thing load) => batch.Goal(load.def.stackLimit);
        internal int BatchSecondsLeft => batch.SecondsLeft(Find.TickManager.TicksGame - batchTick);

        /// <summary>
        /// Decides whether the stack has to stay. Once it may go, it does not stop again on this belt,
        /// even if an arm takes a part of it on the way.
        /// </summary>
        private bool HoldsBatch(Thing load)
        {
            if (batch.Mode == BatchMode.PassThrough || batchSent) return false;
            if (IsIncomplete(load) && !AnotherLoadWaits(load)) return true;
            batchSent = true;
            Transit?.Changed();
            return false;
        }

        // Without this a line with several kinds of items would wait for the timer, or forever.
        private bool AnotherLoadWaits(Thing load)
        {
            for (int i = 0; i < 4; i++)
            {
                var cell = Position + new Rot4(i).FacingCell;
                if (!cell.InBounds(Map)) continue;
                foreach (var thing in cell.GetThingList(Map))
                    if (thing is Building_BeltConveyor belt && belt.CarryingThing() is { } next && !belt.IsEndOfLine &&
                        belt.IsActive() && belt.WantsToEnter(this) && (!load.CanStackWith(next) ||
                        // A turntable gives away whole stacks only.
                        belt is Building_BeltSplitter && load.stackCount + next.stackCount > load.def.stackLimit))
                        return true;
            }
            return false;
        }

        private void StartBatch()
        {
            batchSent = false;
            batchTick = Find.TickManager.TicksGame;
        }

        private void WakeBatch()
        {
            Transit?.Changed();
            if (stuck && !Collecting) NortifyReceivable();
        }

        /********* Places kept for turntables **********/
        private Building_BeltSplitter claim;
        /// <summary>The turntable whose stack is on its way here. Nothing else may enter the empty belt.</summary>
        internal Building_BeltSplitter Claimant => claim is { Spawned: true } && claim.SendsTo(this) ? claim : null;

        internal void RestoreClaim(Building_BeltSplitter table) => claim = table;

        /// <summary>
        /// Keeps a place for a stack that would arrive at the given tick. Succeeds only if the belt is empty
        /// or its own load is certain to leave by then.
        /// </summary>
        internal bool TryClaim(Building_BeltSplitter table, Thing load, int arrival)
        {
            if (!IsActive() || Claimant is { } other && other != table) return false;
            // A standing stack may take up the whole new one. A moving one leaves before they meet.
            bool merges = State != WorkingState.Ready && stuck && CarryingThing() is { } held &&
                HasRoomFor(load) && held.stackCount + load.stackCount <= held.def.stackLimit;
            if (!merges)
            {
                if (HasLooseGoods()) return false;
                if (HasOtherFeeder(table))
                {
                    // Lines that meet here take turns.
                    if (State != WorkingState.Ready || ArrivedFrom.IsValid && Position - ArrivedFrom.FacingCell == table.Position)
                        return false;
                }
                else if (!LeavesBy(arrival, MaxForecast)) return false;
            }
            claim = table;
            return true;
        }

        // Far enough ahead for a stop to be seen in time. The limit also ends a search along a closed loop.
        private const int MaxForecast = 16;

        /// <summary>The load leaves in this very tick or the next one.</summary>
        internal bool IsLeaving => State != WorkingState.Ready && !stuck && !IsEndOfLine && !Collecting &&
            HandoffTick <= Find.TickManager.TicksGame + 1;

        private bool LeavesBy(int tick, int depth)
        {
            if (!IsActive()) return false;
            if (State == WorkingState.Ready) return true;
            int handoff = HandoffTick;
            if (stuck || IsEndOfLine || handoff > tick || Collecting) return false;
            if (OutputBelt() is not { } output) return CanOutput(CarryingThing());
            if (output is not Building_BeltConveyor next) return output.CanAcceptNow(CarryingThing());
            if (depth == 0) return !next.stuck;
            var owner = next.Claimant;
            return owner == this || owner == null && !next.HasOtherFeeder(this) && next.LeavesBy(handoff, depth - 1);
        }

        private bool HasLooseGoods()
        {
            if (IsUnderground || State != WorkingState.Ready) return false;
            foreach (var thing in Position.GetThingList(Map))
                if (thing.def.EverHaulable) return true;
            return false;
        }

        private bool HasOtherFeeder(Building_BeltConveyor except)
        {
            for (int i = 0; i < 4; i++)
            {
                var cell = Position + new Rot4(i).FacingCell;
                if (!cell.InBounds(Map)) continue;
                foreach (var thing in cell.GetThingList(Map))
                    if (thing is Building_BeltConveyor belt && belt != except && belt.State != WorkingState.Ready &&
                        !belt.IsEndOfLine && !belt.Collecting && belt.IsActive() && belt.WantsToEnter(this)) return true;
            }
            return false;
        }

        private protected virtual bool WantsToEnter(Building_BeltConveyor belt) => OutputBelt() == belt;

        /// <summary>A turntable holds a stack in its middle until one of its exits has a place for it.</summary>
        private protected virtual bool HoldsNewStack => false;

        internal void MatchSpeed(float speed)
        {
            if (matchedSpeed == speed) return;
            ChangeSpeed(ref matchedSpeed, speed);
            Transit?.Changed();
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            var targets = AllNearbyLinkables().ToList();
            var component = PatchStorageUtil.GetPRFMapComponent(Map);
            component.NextBeltCache.Clear();
            component.BeltSpeeds.Remove(this);
            component.Belts.Remove(this);
            InvalidateConnections(Map);
            base.DeSpawn(mode);

            if (!GravshipTransfer.Departing)
            {
               targets.ForEach(x => x.Unlink(this));
            }

        }
        // What does this even mean for a building, anyway?
        public override bool CanStackWith(Thing other)
        {
            return base.CanStackWith(other) && State == WorkingState.Ready;
        }

        /********* Display **********/
        public bool HideItems => !IsUnderground && State != WorkingState.Ready;
        /// <summary>
        /// Output directions used by the Linked Graphic for drawing little arrows
        /// </summary>
        public virtual IEnumerable<Rot4> ActiveOutputDirections
        {
            get { yield return Rotation; }
        }

        private protected PickupWait pickupWait;

        internal Vector2 PickupPoint() => CarryPosition().MapToUIPosition();

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (IsUnderground && !OverlayDrawHandler_UGConveyor.ShouldDraw)
            {
                // 地下コンベアの場合には表示しない.
                return;
            }
            if (pickupWait.HasCandidate && (State == WorkingState.Ready || stuck || State == WorkingState.Placing) && IsActive())
                pickupWait.Draw(this);
            var carryingThing = CarryingThing();
            if (carryingThing is null || Find.CameraDriver.CurrentZoom != CameraZoomRange.Closest) return;
            Vector2 result = Find.Camera.WorldToScreenPoint(CarryPosition() + new Vector3(0, 0, -0.4f)) / Prefs.UIScale;
            result.y = (float)UI.screenHeight - result.y;
            var count = Collecting ? carryingThing.stackCount + " / " + BatchGoal(carryingThing) : carryingThing.stackCount.ToStringCached();
            GenMapUI.DrawThingLabel(result, count, GenMapUI.DefaultThingLabelColor);
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            if (phase != DrawPhase.Draw) return; //Crashes when drawing 2 things at the same time in some of the other phases
            if (IsUnderground && !OverlayDrawHandler_UGConveyor.ShouldDraw)
            {
                // 地下コンベアの場合には表示しない.
                return;
            }
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);
            if (State != WorkingState.Ready)
            {
                DrawCarried();
            }
        }

        //Cache results of expensive calls
        Graphic drawCarried_GraphicBase = null;
        Graphic drawCarried_GraphicDB = null;

        /// <summary>
        /// Draw the carried item (there should be one). This allows
        ///   derived classes to decide when/how to draw their items.
        /// </summary>
        public virtual void DrawCarried()
        {
            var thing = CarryingThing();
            if (thing is null) return;
            var scale = modExtension_Conveyor?.carriedItemScale ?? defaultCarriedItemScale;
            // Legacy rendering for external belts can use a stack-specific graphic.
            if (drawCarried_GraphicBase == null)
            {
                var graphic = thing.Graphic;
                drawCarried_GraphicBase = graphic.ExtractInnerGraphicFor(thing) ?? graphic;
            }
            // Graphic's GetCopy() fails on any Graphic_RandomRotated
            //   And on minified things.  And who knows what else?
            //   There is no easy way to get around this, but this seems
            //   to work the best so far:
            var gd = thing.def.graphicData ?? drawCarried_GraphicBase.data;
            if (gd == null)
            {
                thing.DrawNowAt(CarryPosition());
                return;
            }
            drawCarried_GraphicDB ??= GraphicDatabase.Get(gd.graphicClass, gd.texPath, drawCarried_GraphicBase.Shader,
                      new Vector2(scale, scale), drawCarried_GraphicBase.color, drawCarried_GraphicBase.colorTwo);
            drawCarried_GraphicDB.Draw(CarryPosition(), thing.Rotation,thing, 0f);
        }
        protected Vector3 CarryPosition()
        {
            var basePosition = this.TrueCenter() + new Vector3(0, carriedItemDrawHeight, 0);
            if (Transit != null && Transit.TryGetCargo(out var shown))
            {
                shown.y = basePosition.y;
                return shown;
            }
            if (IsEndOfLine)
            {
                return basePosition;
            }
            return (basePosition + OutputDirection.FacingCell.ToVector3() * (1f - Mathf.Clamp01(WorkLeft)));

        }
        protected void CalculateCarriedItemDrawHeight()
        {
            var nextBelt = OutputBelt();
            if (nextBelt != null)
            {
                var theirs = nextBelt.CarriedItemDrawHeight;
                var ours = CarriedItemDrawHeight;
                if (ours < theirs)
                {  //comparing whose is higher - what, are
                    //                    conveyor belts schoolboys?
                    carriedItemDrawHeight = theirs - this.TrueCenter().y;
                    return;
                }
            }
            carriedItemDrawHeight = defaultCarriedItemDrawHeight;
        }
        /// <summary>
        /// External use only - default draw height for carried items
        /// </summary>
        public float CarriedItemDrawHeight => this.TrueCenter().y + defaultCarriedItemDrawHeight;

        internal Building_BeltConveyor NextBelt => OutputBelt() as Building_BeltConveyor;

        /// <summary>What the belt does with its stack now, in one line.</summary>
        internal string BatchStatus()
        {
            static string Text(string key, params NamedArgument[] values) =>
                ("RFE_Batch_" + key).Translate(values).ToString();
            if (IsEndOfLine) return "PRF.Conveyor.IsAtEndOfLine".Translate();
            if (CarryingThing() is not { } load)
                return Text(batch.Mode == BatchMode.PassThrough ? "Passing" : "Waiting");
            if (Collecting)
                return batch.Timed ? Text("CollectingTimed", load.stackCount, BatchGoal(load), BatchSecondsLeft)
                    : Text("Collecting", load.stackCount, BatchGoal(load));
            return batch.Mode == BatchMode.PassThrough ? Text("Passing")
                : Text(stuck ? "Blocked" : "Sending", load.stackCount);
        }

        public override string GetInspectString()
        {
            var text = base.GetInspectString();
            // The info card cannot name the speed of a part that adapts to its neighbors.
            if (FollowsNeighbors)
                text += "\n" + "PRF_UTD_CompProperties_PowerWorkSetting_Speed".Translate(Speed.ToString("0.##"));
            if (IsEndOfLine) text += "\n" + "PRF.Conveyor.IsAtEndOfLine".Translate();
            else if (batch.Mode != BatchMode.PassThrough) text += "\n" + BatchStatus();
            return text;
        }

        /******** IPRF logic *********/
        public override bool AcceptsThing(Thing newThing, IPRF_Building giver = null)
        {
            Debug.Warning(Debug.Flag.Conveyors, "" + this + " was asked if it will accept " + newThing);
            if (!IsActive() || StockReservations.Busy(Map, newThing)) return false;
            // verify proper levels:
            if (giver is IBeltConveyorLinkable linkableGiver)
            {
                if (!CanLinkFrom(linkableGiver, false)) return false;
            }
            else
            {
                // If the giver is not a IBeltConveyorLinkable we should assume that the giver is above the ground
                // UG Belts should not receive items per default from above ground buildings
                if (IsUnderground) return false;
            }
            Debug.Message(Debug.Flag.Conveyors, "  It can accept items from " +
                (giver == null ? "that direction." : giver.ToString()));
            if (State == WorkingState.Ready)
            {
                if (giver != this && Claimant is { } table && table != giver) return false;
                // Note: I don't think there is any benefit to
                //   an item being spanwed?  But what do I know?
                if (newThing.Spawned) newThing.DeSpawn();
                Debug.Message(Debug.Flag.Conveyors, "  And accepted " + newThing
                    + (newThing.Spawned ? "" : " (not spanwed)"));
                newThing.Position = Position;
                NoteArrival(newThing, giver);
                StartBatch();
                // A held stack only passes through the job. The placing step then looks for an exit.
                stuck = HoldsNewStack;
                ForceStartWork(newThing, stuck ? WorkAmountPerTick : 1f);
                return true;
            }
            else
            {
                //Product must be empty for that error

                Thing target;
                if (State == WorkingState.Working)
                {
                    target = Working;
                }
                else
                {
                    if(Products.Count == 0)
                    {
                        Log.Error("PRF Belt - products List is Empty");
                        Reset();
                        return false;
                    }
                    target = Products[0];
                }

                Debug.Message(Debug.Flag.Conveyors, "  but busy with " + target +
                                   ". Will try to absorb");
                if (target == newThing || StockReservations.Busy(Map, target)) return false;
                int before = target.stackCount;
                bool absorbed = target.TryAbsorbStack(newThing, true);
                if (batch.Mode != BatchMode.PassThrough && !batchSent)
                {
                    if (target.stackCount > before) batchTick = Find.TickManager.TicksGame;
                    // An arm or a machine has something else for this belt. Other belts are found by AnotherLoadWaits.
                    else if (!absorbed) batchSent = true;
                    WakeBatch();
                }
                return absorbed;
            }
        }

        public bool CanAcceptNow(Thing thing) =>
            (State != WorkingState.Ready || Claimant == null) && HasRoomFor(thing);

        private bool HasRoomFor(Thing thing)
        {
            Debug.Message(Debug.Flag.Conveyors, "  " + this + " was asked if it can accept " + thing);
            if (!IsActive())
            {
                Debug.Message(Debug.Flag.Conveyors, "      but it's not active and can't");
                return false;
            }
            switch (State)
            {
                case WorkingState.Ready:
                    Debug.Message(Debug.Flag.Conveyors, "    Ready state: yes");
                    return true;
                case WorkingState.Working:
                    return ThisCanAcceptThat(Working, thing);
                case WorkingState.Placing:
                    return Products.Count == 0 || ThisCanAcceptThat(Products[0], thing);
                default:
                    return false;
            }
        }

        private bool ThisCanAcceptThat(Thing thing1, Thing thing2)
        {
            if(thing1 is null || thing2 is null)
            {
                Log.Error($"PRF ThisCanAcceptThat On thing is Null! t1: {thing1} t2: {thing2}");
                return false;
            }
            return thing1.CanStackWith(thing2) && thing1.stackCount < thing1.def.stackLimit && !StockReservations.Busy(Map, thing1);
        }

        // We (LWM) are mean and don't allow conveyors to change the "Obey Storage Filters"
        //   setting.  Maybe if zymex is really nice we can change this....
        public override PRFBSetting SettingsOptions => base.SettingsOptions & ~PRFBSetting.optionObeysStorageFilters;

        /******** AutoMachineTool logic *********/
        protected override bool TryStartWorking(out Thing target, out float workAmount)
        {
            pickupWait = default;
            CalculateCarriedItemDrawHeight();
            workAmount = 1f;
            if (IsUnderground)
            {
                target = null;
                return false;
            }
            target = null;
            if (Claimant != null) return false;
            foreach (var thing in Position.GetThingList(Map))
            {
                if (!thing.def.EverHaulable) continue;
                if (StockReservations.Busy(Map, thing))
                {
                    pickupWait.Skipped(thing);
                    continue;
                }
                pickupWait = default;
                target = thing;
                break;
            }
            if (target != null)
            {
                if (target.Spawned) target.DeSpawn();
                target.Position = Position;
            }
            if (target != null)
            {
                NoteArrival(target, null);
                StartBatch();
                thingOwnerInt.TryAdd(target);
            }
            return target != null;
        }
        protected override void ForceStartWork(Thing working, float workAmount)
        {
            CalculateCarriedItemDrawHeight();
            if (thingOwnerInt.Contains(working))
            {
                thingOwnerInt.Remove(working);
            }
            base.ForceStartWork(working, workAmount);
            thingOwnerInt.TryAdd(working);
        }

        // Check the output immediately. CheckWork schedules the next check if still needed.
        protected override bool CheckOnStart => true;

        protected override void Reset()
        {
            //TODO: Underground belts should not spawn items above ground on reset...?
            if (thingOwnerInt.Any)
            {// remove them from care of thingOwner:
                Products = [..thingOwnerInt.InnerListForReading];
                usingThingOwnerInt = true;
                try { thingOwnerInt.Clear(); }
                finally { usingThingOwnerInt = false; }
            }
            base.Reset();
            Products = thingOwnerInt.InnerListForReading;
            // Standalone resets keep the next Ready callback. Full resets cancel everything once.
            if (!ClearingActions) ClearWorkActions();
        }

        /// <summary>
        /// PlaceProduct - the AutoMachineTool product placement.
        /// This is marked `sealed` to make sure internal conveyor logic
        /// is not overridden or messed up.
        /// To override this, override ConveyorPlaceItem() below
        /// </summary>
        protected sealed override bool PlaceProduct(ref List<Thing> things)
        {
            drawCarried_GraphicBase = null;
            drawCarried_GraphicDB = null;
            if (thingOwnerInt.Count == 0)
            {
                // (this can happen if the belt is in Placing mode and something takes it from belt)
                Debug.Message(Debug.Flag.Conveyors, "Conveyor " + this + " no longer has anything to place!!");
                return true; // ready for next action.
            }
            // Has something else taken the Thing away from us? (b/c they are spawned? or something else?)
            // (I don't think anything is actually using this)
            if (WorkInterruption(things[0]))
            {
                Debug.Message(Debug.Flag.Conveyors, "  but something has already moved the item.");
                return true;
            }
            // this will continue to get called every ~30 ticks; this is okay. In case something goes wrong,
            //   it might fix itself.
            if (IsEndOfLine) return false;
            if (StockReservations.Busy(Map, thingOwnerInt[0]))
            {
                pickupWait.Skipped(thingOwnerInt[0]);
                return false;
            }
            var thing = TakeCargo(thingOwnerInt[0]);
            if (thing == null) return true; // trivially true?
            Debug.Warning(Debug.Flag.Conveyors, "Conveyor " + this +
                (stuck ? " is stuck with " : " is about to try placing ----- ") + thing);
            if (stuck)
            {
                thingOwnerInt.TryAdd(thing); // put it back
                TryUnstick(thing);
                return false; // whatever happens in TryUnstick, we're not placing *this* iteration
            }

            // Do Conveyor placement. A fast belt gets here before CheckWork could stop an incomplete batch.
            if (!HoldsBatch(thing) && ConveyorPlaceItem(thing)) return true;
            // 配置失敗.
            // Placement failure
            thingOwnerInt.TryAdd(thing); // put back
            Debug.Message(Debug.Flag.Conveyors, "    Could not place it. Stuck.");
            ChangeStuckStatus(thing, true);
            return false; // not ready for next work
        }

        /// <summary>
        /// Use this to actually place an item; you have full control over it
        /// return `false` to return control to belt
        /// </summary>
        protected virtual bool ConveyorPlaceItem(Thing thing)
        {
            // Try to send to another conveyor first:
            // コンベアある場合、そっちに流す.
            var outputBelt = OutputBelt();
            if (outputBelt != null)
            {
                if (outputBelt.AcceptsThing(thing, this))
                {
                    NotifyAroundSender();
                    stuck = false;
                    Debug.Message(Debug.Flag.Conveyors, " and successfully passed it to " + outputBelt);
                    return true;
                }
                Debug.Message(Debug.Flag.Conveyors, " but next belt cannot take it now; stuck.");
                // Don't try anything else if other belt is busy
            }
            else // if no conveyor, place if can
            {
                Debug.Message(Debug.Flag.Conveyors, "  trying to place at end of conveyor:");
                if (CanSendToLevel(ConveyorLevel.Ground) && this.PRFTryPlaceThing(thing, OutputCell(), Map))
                {
                    NotifyAroundSender();
                    stuck = false;
                    Debug.Message(Debug.Flag.Conveyors, "Successfully placed!");
                    return true;
                }
            }
            return false;
        }

        protected Thing CarryingThing()
        {
            if (State == WorkingState.Working)
            {
                return Working;
            }
            else if (State == WorkingState.Placing)
            {
                if (Products == null || Products.Count == 0) return null;
                return Products[0];
            }
            return null;
        }


        /// <summary>
        /// Return the first belt, that this can send to
        /// </summary>
        /// <returns>The belt, or null if none found</returns>
        protected virtual IBeltConveyorLinkable OutputBelt()
        {
            var cache = PatchStorageUtil.GetPRFMapComponent(Map).NextBeltCache;
            if (cache.TryGetValue(this, out var nextBelt)) return nextBelt;
            foreach (var thing in OutputCell().GetThingList(Map))
            {
                if (thing is not IBeltConveyorLinkable candidate ||
                    !CanLinkTo(candidate, false) || !candidate.CanLinkFrom(this)) continue;
                nextBelt = candidate;
                break;
            }
            cache.Add(this, nextBelt);
            return nextBelt;
        }

        protected IEnumerable<IBeltConveyorLinkable> AllNearbyLinkables()
        {
            return Enumerable.Range(0, 4).Select(i => Position + new Rot4(i).FacingCell)
                .Where(c => c.InBounds(Map))
                .SelectMany(c => c.GetThingList(Map))
                .OfType<IBeltConveyorLinkable>();
        }

        protected void NotifyAroundSender()
        {
            var back = Rotation.Opposite;
            NotifySenders(back);
            NotifySenders(back.RotateAsNew(RotationDirection.Clockwise));
            NotifySenders(back.RotateAsNew(RotationDirection.Counterclockwise));
        }

        private void NotifySenders(Rot4 side)
        {
            var cell = Position + side.FacingCell;
            if (!cell.InBounds(Map)) return;
            var things = cell.GetThingList(Map);
            int count = things.Count;
            if (count == 0) return;
            if (count == 1)
            {
                Notify(things[0]);
                return;
            }

            // A third-party sender can change the cell during notification.
            var snapshot = ArrayPool<Thing>.Shared.Rent(count);
            try
            {
                things.CopyTo(snapshot);
                for (int i = 0; i < count; i++) Notify(snapshot[i]);
            }
            finally
            {
                ArrayPool<Thing>.Shared.Return(snapshot, clearArray: true);
            }

            static void Notify(Thing thing)
            {
                if (thing.def.category == ThingCategory.Building && thing is IBeltConveyorSender sender)
                    sender.NortifyReceivable();
            }
        }

        protected override bool WorkInterruption(Thing working)
        {
            if (working is null)
            {
                Log.Error("PRF - WorkInterruption Null Thing");
                return true;
            }
            return working.holdingOwner != thingOwnerInt;
        }

        protected override bool FinishWorking(Thing working, out List<Thing> outputProducts)
        {
            outputProducts = Products;
            return outputProducts.Count > 0;
        }

        protected override void CheckWork()
        {
            if (!Spawned) return; // maybe a callback hits this after it's destroyed?
            if (thingOwnerInt.Count == 0 || thingOwnerInt[0] == null || IsEndOfLine)
            {
                Debug.Message(Debug.Flag.Conveyors, "      CheckWork: " + this + " empty or EndOfLine");
                return;
            }
            if (stuck)
            {
                Debug.Message(Debug.Flag.Conveyors, "      CheckWork: " + this + " am I still stuck?");
                if (CanOutput(working))
                {
                    // start going forward again:
                    ChangeStuckStatus(working);
                }
            }
            else
            {
                Debug.Message(Debug.Flag.Conveyors, "      CheckWork: " + this + " checking if all is well");
                CalculateCarriedItemDrawHeight();
                // if work done is below stuckDrawPercent, let it continue forward
                if (WorkLeft < 1 - stuckDrawPercent)
                {
                    if (!CanOutput(working))
                    {
                        ChangeStuckStatus(working);
                        return;
                    }
                }
            }
            base.CheckWork();
        }
        protected virtual bool CanOutput(Thing thing)
        {
            pickupWait = default;
            if (thing is null)
            {
                return true; // Sure? Nothing to place, so can place it trivially.
            }
            if (HoldsBatch(thing)) return false;
            var belt = OutputBelt();
            if (belt != null)
            {
                Debug.Message(Debug.Flag.Conveyors,
                    "  CanOutput: Testing can " + " accept " + thing);
                bool open = belt is Building_BeltConveyor { Claimant: { } table } && table == this || belt.CanAcceptNow(thing);
                if (!open && belt is Building_BeltConveyor next && next.IsActive() && next.CarryingThing() is { } load &&
                    load.stackCount < load.def.stackLimit && load.CanStackWith(thing) && StockReservations.Busy(Map, load))
                    pickupWait.Skipped(load);
                return open;
            }
            Debug.Message(Debug.Flag.Conveyors, "    No belts can take " + thing);
            if (!CanSendToLevel(ConveyorLevel.Ground)) return false;
            if (OutputToEntireStockpile)
            {
                var slotGroup = OutputCell().GetSlotGroup(Map);
                if (slotGroup != null)
                {
                    if (PlaceThingUtility.CanPlaceThingInSlotGroup(thing, slotGroup, Map)) return true;
                    NoteBlockedReceiver(thing, OutputCell());
                    return false;
                }
            }
            if (PlaceThingUtility.CanPlaceAt(OutputCell(), Map, thing)) return true;
            NoteBlockedReceiver(thing, OutputCell());
            return false;
        }

        protected void NoteBlockedReceiver(Thing thing, IntVec3 cell)
        {
            foreach (var other in cell.GetThingList(Map))
                if (other.def == thing.def && other.stackCount < other.def.stackLimit &&
                    other.CanStackWith(thing) && StockReservations.Busy(Map, other))
                    pickupWait.Skipped(other);
        }

        /// <summary>
        /// Attempt to change status from stuck to working
        /// </summary>
        /// <returns><c>true</c>, if unstuck, <c>false</c> otherwise.</returns>
        /// <param name="t">T.</param>
        protected virtual bool TryUnstick(Thing t)
        {
            // a simple check to see if we should be unstuck:
            if (!stuck) return true; // ??  Only call if stuck, please
            if (!CanOutput(t)) return false;
            ChangeStuckStatus(t, false);
            return true;
        }
        protected void ChangeStuckStatus(Thing t, bool? willBeStuck = null)
        {
            willBeStuck ??= !stuck;
            usingThingOwnerInt = true;
            try { thingOwnerInt.Clear(); }
            finally { usingThingOwnerInt = false; }
            working = null;
            if ((bool)willBeStuck)
            {
                Debug.Message(Debug.Flag.Conveyors, this + " is now stuck with " + t);
                ForceStartWork(t, 1 - stuckDrawPercent
                        - Mathf.Clamp01(WorkLeft));
                stuck = true;
            }
            else
            {
                Debug.Message(Debug.Flag.Conveyors, this + " is no longer stuck with " + t);
                ForceStartWork(t, 1 - stuckDrawPercent
                          - Mathf.Clamp(WorkLeft, 0, 1 - stuckDrawPercent));
                stuck = false;
            }
        }
        protected static readonly ConveyorLevel[] Levels = Enum.GetValues<ConveyorLevel>();

        public virtual bool CanLinkTo(IBeltConveyorLinkable otherBeltLinkable, bool checkPosition = true)
        {
            // First test: level (e.g., Ground vs Underground):
            var flag = false;
            // Loop through enum:
            //   (Seriously, C#, this is stupid syntax)
            foreach (var level in Levels)
            {
                if (CanSendToLevel(level) && otherBeltLinkable.CanReceiveFromLevel(level))
                {
                    flag = true;
                    break;
                }
            }
            if (!flag) return false;
            if (!checkPosition) return true;
            // Conveyor Belts can link forward:
            return (OutputCell() == otherBeltLinkable.Position);
        }
        public virtual bool CanLinkFrom(IBeltConveyorLinkable otherBeltLinkable, bool checkPosition = true)
        {
            // First test: level (e.g., Ground vs Underground):
            var flag = false;
            // Loop through enum:
            //   (Seriously, C#, this is stupid syntax)
            foreach (var level in Levels)
            {
                if (CanReceiveFromLevel(level) && otherBeltLinkable.CanSendToLevel(level))
                {
                    flag = true;
                    break;
                }
            }
            if (!flag) return false;
            if (!checkPosition) return true;
            // If you can dump it on a conveyor belt, it will take it.
            // But it does assume you are right next to the belt?
            // And it doesn't like it if something right in front of it tries
            //   to give it something - what is it going to do, give it back?
            if (OutputCell() == otherBeltLinkable.Position) return false;
            return Position.AdjacentToCardinal(otherBeltLinkable.Position);
        }
        public virtual bool HasLinkWith(IBeltConveyorLinkable otherBelt)
        {
            // TODO: should we cache these?
            return (CanLinkTo(otherBelt) && otherBelt.CanLinkFrom(this))
                || (otherBelt.CanLinkTo(this) && CanLinkFrom(otherBelt));
        }

        public Thing Carrying() => CarryingThing();

        // Stock on the way. Belts of other factions do not belong to the colony.
        internal List<Thing> CountedCargo => Faction == Faction.OfPlayer ? thingOwnerInt.InnerListForReading : NoCargo;
        private static readonly List<Thing> NoCargo = [];

        // Static Constructor: rgister with Settings ITab:
        static Building_BeltConveyor()
        {
            ITab_ProductionSettings.RegisterSetting(ShowEndOfLineSetting, HeightForEolSetting, DoEOLSettingsWindowContents);
        }
        // End of Line setting: is the conveyor at the end of its line
        //   If it is, it should hold onto whatever it has unless something takes it?
        static bool ShowEndOfLineSetting(Thing t)
        {
            return (t is IBeltConveyorLinkable);
        }

        private static float HeightForEolSetting(Thing t)
        {
            return 23f;
        }
        static void DoEOLSettingsWindowContents(Thing t, Listing_Standard list)
        {
            if (t is not IBeltConveyorLinkable belt) return;
            bool tmp = belt.IsEndOfLine;
            list.CheckboxLabeled("PRF.Conveyor.IsEndOfLineSetting".Translate(), ref tmp,
                "PRF.Conveyor.IsEndOfLineSetting.Desc".Translate());
            if (tmp != belt.IsEndOfLine) belt.IsEndOfLine = tmp;
        }


        public static bool CanDefSendToRot4AtLevel(ThingDef def, Rot4 defRotation,
                             Rot4 queryRotation, ConveyorLevel queryLevel)
        {
            // Not going to error check here: if there's a config error, there will be prominent
            //   red error messages in the log.
            if (queryLevel == ConveyorLevel.Underground)
            {
                if (def.GetModExtension<ModExtension_Conveyor>()?.underground != true)
                    return false;
            }
            else
            { // Ground
                if (def.GetModExtension<ModExtension_Conveyor>()?.underground == true)
                    return false;
            }
            return defRotation == queryRotation;
        }
        /*public static IEnumerable<Rot4> AllRot4DefCanSendToAtLevel(ThingDef def, Rot4 defRotation,
            ConveyorLevel level) {
            if (level == ConveyorLevel.Underground &&
                 def.GetModExtension<ModExtension_Conveyor>().underground)//wrong
                yield return new Rot4(defRotation.AsInt);
        }*/
        public static bool CanDefReceiveFromRot4AtLevel(ThingDef def, Rot4 defRotation,
                      Rot4 queryRotation, ConveyorLevel queryLevel)
        {
            if ((queryLevel == ConveyorLevel.Ground &&
                 def.GetModExtension<ModExtension_Conveyor>()?.underground != true)
                || (queryLevel == ConveyorLevel.Underground &&
                    def.GetModExtension<ModExtension_Conveyor>()?.underground == true))
                return (defRotation != queryRotation);
            return false;
        }
    }
}
