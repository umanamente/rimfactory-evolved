using ProjectRimFactory.Common;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using static ProjectRimFactory.AutoMachineTool.Ops;
using Debug = ProjectRimFactory.Common.Debug;

namespace ProjectRimFactory.AutoMachineTool
{
    /***************************************
     *  The belt splitter has several features normal conveyor belts don't have.
     *   * Omnidirectional - it can take in links from any direction and give them out
     *     in any direction.
     *   * It caches valid output links and can even turn them off (block output to 
     *     them entirely)
     *   * It switches where the next output item goes each time (splitting input
     *     items among output lines)
     *     * NOTE: this may need further consideration with multiple inputs
     *   * Its graphic has an extra building on top of it.
     */
    public class Building_BeltSplitter : Building_BeltConveyor
    {
        private Rot4 dest = Rot4.Random; // start in random direction if more than one available
        // The disc uses this visual heading only. Routing still uses the saved destination.
        internal Rot4 ArrivalHeading { get; private set; } = Rot4.Invalid;
        internal Rot4 Destination => dest;
        // While every suitable exit is busy, dest falls back to the facing of the table.
        // That side may be closed or refuse the stack, so the display must not send it there.
        internal bool LeavesThrough(Rot4 side, Thing stack) =>
            outputLinks.TryGetValue(side, out var link) && link.Allows(stack);

        public Dictionary<Rot4, OutputLink> OutputLinks => outputLinks;
        public IEnumerable<IBeltConveyorLinkable> IncomingLinks => incomingLinks;
        private Dictionary<Rot4, OutputLink> outputLinks = new();
        [Unsaved]
        private readonly HashSet<IBeltConveyorLinkable> incomingLinks = [];

        public Building_BeltSplitter() : base()
        {
            // Conveyors are dumb. They just dump their stuff onto the ground when they end!
            //   But splitters are smart, they can figure stuff out:
            obeysStorageFilters = true;
        }
        public override PRFBSetting SettingsOptions =>
            // allow player to change this at playtime:
            base.SettingsOptions | PRFBSetting.optionObeysStorageFilters;

        protected override Rot4 OutputDirection => dest;
        internal override bool HoldsOutput(Thing item)
        {
            foreach (var (direction, output) in outputLinks)
                if (Position + direction.FacingCell == item.Position && output.link == null && output.Allows(item))
                    return true;
            return false;
        }
        public override IEnumerable<Rot4> ActiveOutputDirections
        {
            get { return outputLinks.Where(kvp => kvp.Value.Active).Select(kvp => kvp.Key); }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos())
                yield return gizmo;
            if (Faction == Faction.OfPlayer)
                yield return new SplitterRouteCommand(SplitterTarget.For(this));
        }
        public override bool IsEndOfLine
        {
            get
            {
                Debug.Message(Debug.Flag.Benchmark, "Is end of line? " +
                    outputLinks.Any(kvp => kvp.Value.Active) + "/" + base.IsEndOfLine);
                return outputLinks.Any(kvp => kvp.Value.Active) && base.IsEndOfLine;
            }
            set
            {
                if (value == true && !outputLinks.Any(kvp => kvp.Value.Active))
                {
                    Messages.Message("PRF.Conveyor.Splitter.MustHaveActiveOutput".Translate(), this,
                        MessageTypeDefOf.CautionInput);
                    return;
                }
                base.IsEndOfLine = value;
            }
        }

        // TODO: revisit:
        //public bool HideItems => !this.IsUnderground && this.State != WorkingState.Ready;
        //public bool HideRightClickMenus => !this.IsUnderground && this.State != WorkingState.Ready;
        //public bool ForbidPawnOutput => !this.IsUnderground && this.State != WorkingState.Ready;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref dest, "dest");
            Scribe_Collections.Look(ref outputLinks, "outputLinks", LookMode.Value, LookMode.Deep);
        }

        /*public override void PostMapInit()
        {
            // maybe this should do the Link() stuff SpawnSetup does?
            base.PostMapInit();
        }*/

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            ShowProgressBar = false;

            if (GravshipTransfer.Landing)
            {
                var rotInCurrentLanding = Find.CurrentGravship.Rotation;
                
                OutputLink[] tempCopy =
                [
                    outputLinks.GetValueOrDefault(Rot4.North,null), outputLinks.GetValueOrDefault(Rot4.East,null), 
                    outputLinks.GetValueOrDefault(Rot4.South,null), outputLinks.GetValueOrDefault(Rot4.West,null)
                ];
                outputLinks.Clear();
                for (int i = 0; i < tempCopy.Length; i++)
                {
                    var link = tempCopy[i];
                    if (link is null) continue;
                    var newRot = new Rot4((i + rotInCurrentLanding.AsInt) % 4);
                    outputLinks.Add(newRot, link);
                }
            }
            
            //outputLinks.Clear(); // TOD\O <) ??
            incomingLinks.Clear();

            var links = AllNearbyLinks().ToList();
            foreach (var c in links)
            {
                c.Link(this);
                Link(c);
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            foreach (var c in AllNearbyLinkables())
            {
                c.Unlink(this);
            }
            base.DeSpawn(mode);

            if (!GravshipTransfer.Departing)
            {
                outputLinks.Clear();
            }
            incomingLinks.Clear(); 
        }
        /// <summary>
        /// If the graphic changes - for example, the number of arrows for output
        ///    we probably need to refresh the graphic.  So, call this from Link,
        ///    Unlink, and anything that changes whether links are active.
        /// </summary>
        private void UpdateGraphic()
        {
            if (Spawned) Map.mapDrawer.MapMeshDirty(Position,
                MapMeshFlagDefOf.Buildings | MapMeshFlagDefOf.Things);
        }

        // What does this even mean?
        public override bool CanStackWith(Thing other)
        {
            return base.CanStackWith(other) && State == WorkingState.Ready;
        }

        // The exit is chosen before the stack starts to move, together with a place behind it.
        // Until then the stack stays in the middle, and on its way it does not change the exit.
        private bool holdsNewStack;
        private protected override bool HoldsNewStack => holdsNewStack;
        // After a failed attempt the stack first returns to the middle. Only then may it leave another way.
        [Unsaved] private int otherExitsFrom;

        internal bool SendsTo(Building_BeltConveyor belt) => State != WorkingState.Ready && !stuck &&
            outputLinks.TryGetValue(dest, out var output) && output.Active && output.link == belt;

        private protected override bool WantsToEnter(Building_BeltConveyor belt)
        {
            if (!stuck) return SendsTo(belt);
            var load = CarryingThing();
            foreach (var output in outputLinks.Values)
                if (output.link == belt && load != null && output.Allows(load)) return true;
            return false;
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            if (outputLinks.TryGetValue(dest, out var output) && output.link is Building_BeltConveyor belt && SendsTo(belt))
                belt.RestoreClaim(this);
        }

        protected override void CheckWork()
        {
            bool moving = !stuck;
            base.CheckWork();
            if (moving && stuck) ReturnFirst();
        }

        protected override void Placing()
        {
            bool moving = !stuck;
            // In a dense line both stacks move on in the same tick. Let the one in front go first.
            if (moving && State == WorkingState.Placing && Spawned &&
                OutputBelt() is Building_BeltConveyor { IsLeaving: true } next && next.Claimant == this)
            {
                MapManager.NextAction(PlacingCallback);
                return;
            }
            base.Placing();
            if (State != WorkingState.Placing || !stuck) return;
            if (moving) ReturnFirst();
            // An exit can become free before the next regular attempt.
            int now = Find.TickManager.TicksGame, wait = int.MaxValue;
            foreach (var output in outputLinks.Values)
                if (output.link is Building_BeltConveyor { IsStuck: false } belt && output.Allows(Products[0]))
                {
                    int ticks = belt.HandoffTick - now - CycleTicks(1);
                    if (ticks > 0) wait = Math.Min(wait, ticks);
                }
            if (wait >= 30) return;
            MapManager.RemoveAfterAction(PlacingCallback);
            MapManager.AfterAction(wait, PlacingCallback);
        }

        private void ReturnFirst() => otherExitsFrom = Find.TickManager.TicksGame + 3 * CycleTicks(1);

        public override bool AcceptsThing(Thing newThing, IPRF_Building giver = null)
        {
            var origState = State;
            var previous = dest;
            // Starting work can forward the item synchronously. Choose its exit first.
            if (origState == WorkingState.Ready)
            {
                if (giver != this) otherExitsFrom = 0;
                holdsNewStack = !NextDirection(newThing, out var exit);
                if (!holdsNewStack) dest = exit;
            }
            var accepts = base.AcceptsThing(newThing, giver);
            if (!accepts && origState == WorkingState.Ready) dest = previous;
            if (accepts && origState == WorkingState.Ready)
            {
                // A new choice of exit does not change where the stack came from.
                if (giver != this) ArrivalHeading = giver is Thing source && Position.AdjacentToCardinal(source.Position)
                    ? Rot4.FromIntVec3(Position - source.Position) : Rotation;
                Debug.Message(Debug.Flag.Conveyors, "  Spitter " + this
                              + " decided " + newThing + " should go " + dest.ToStringHuman());
                return true;
            }
            // accepts could be true here if we aborbed 1 wood into a 4 wood stack.
            return accepts;
        }
        /// <summary>
        /// Try to find a conveyor/location to pass on the next item to.
        /// </summary>
        private bool NextDirection(Thing t, out Rot4 newDir)
        {
            // Keep the previous destination last within its priority. This
            // preserves round-robin order when several exits are available.
            var previous = new Rot4(dest.AsInt);
            int now = Find.TickManager.TicksGame, arrival = now + CycleTicks(1);
            for (var priority = DirectionPriority.VeryHigh; priority >= DirectionPriority.Low; priority--)
            {
                var candidate = previous;
                for (int i = 0; i < 4; i++)
                {
                    candidate.Rotate(RotationDirection.Counterclockwise);
                    if (now < otherExitsFrom && candidate != previous) continue;
                    if (!outputLinks.TryGetValue(candidate, out var link) ||
                        link.Priority != priority || !link.TryClaim(t, arrival)) continue;
                    newDir = candidate;
                    return true;
                }
            }
            newDir = Rotation;
            return false;
        }

        protected override IBeltConveyorLinkable OutputBelt()
        {
            foreach (var kvp in outputLinks)
            {
                if (kvp.Key.FacingCell + Position == OutputCell())
                {
                    if (!kvp.Value.Active) return null;
                    return kvp.Value.link;
                }
            }
            return null;
        }
        protected override bool TryUnstick(Thing t)
        {
            if (StockReservations.Busy(Map, t)) return false;
            if (!NextDirection(t, out Rot4 tmp))
            {
                pickupWait = default;
                foreach (var (side, output) in outputLinks)
                    if (output.link == null && output.Allows(t)) NoteBlockedReceiver(t, Position + side.FacingCell);
                return false; // we tried
            }
            Debug.Message(Debug.Flag.Conveyors, "        checked, going to try new direction " + tmp.ToStringHuman());
            if (thingOwnerInt.Contains(t))
                thingOwnerInt.Take(t);
            else
                Reset(); // Calling Take() also Reset()s
            AcceptsThing(t, this); // should always work
            return true;
        }
        protected override bool CanOutput(Thing thing)
        {
            pickupWait = default;
            if (thing == null) return true;
            // A waiting stack is released by TryUnstick, which looks at all exits.
            if (stuck) return false;
            if (outputLinks.TryGetValue(dest, out var output))
            {
                if (output.TryClaim(thing, HandoffTick)) return true;
                if (output.link == null && output.Allows(thing)) NoteBlockedReceiver(thing, OutputCell());
                return false;
            }
            Debug.Message(Debug.Flag.Conveyors,
                "  CanOutput: No output link to the " + dest.ToStringHuman());
            return false;
        }

        protected override bool ConveyorPlaceItem(Thing thing)
        {
            Debug.Warning(Debug.Flag.Conveyors, "Splitter " + this + " is about to try placing " + thing);
            var output = outputLinks.TryGetValue(dest, null);
            if (output != null && output.Allows(thing))
            {
                if (output.TryPlace(thing))
                {
                    NotifyAroundSender();
                    stuck = false;
                    return true;
                }
            }
            // 配置失敗.
            // Placement failure. The stack returns to the middle and waits for a place there.
            Debug.Message(Debug.Flag.Conveyors, "" + this + "Failed to place " + dest.ToStringHuman());
            return false;
        }

        /***************** Outgoing/Incoming Links ********************/
        public override void Link(IBeltConveyorLinkable link)
        {
            if (CanLinkTo(link) && link.CanLinkFrom(this))
            {
                if (PositionToRot4(link, out Rot4 r))
                {
                    UpdateGraphic();
                    if (outputLinks.TryGetValue(r, out var outputLink))
                    {
                        outputLink.link = link;
                        outputLink.BlockedByInput = false;
                    }
                    else
                    {
                        outputLinks[r] = new OutputLink(this, link);
                    }
                }
            }

            if (!CanLinkFrom(link) || !link.CanLinkTo(this)) return;
            UpdateGraphic();
            incomingLinks.Add(link);
            if (PositionToRot4(link, out var rot4))
            {
                if (outputLinks.TryGetValue(rot4, out var output) && IsInputtingIntoThis(link, rot4))
                {
                    // Recompute on spawn and on rotation. A temporary input should
                    // not overwrite the saved open/closed setting of a belt exit.
                    if (output.link == link && link.GetType() == typeof(Building_BeltConveyor))
                        output.BlockedByInput = true;
                    else
                        output.Active = false;
                }
            }
        }


        /// <summary>
        /// Helper Function use to Check if a IBeltConveyorLinkable is acting as an Input for this building
        /// </summary>
        /// <param name="link">IBeltConveyorLinkable</param>
        /// <param name="r">Direction of the IBeltConveyorLinkable</param>
        /// <returns>True if link acts as an Input</returns>
        public static bool IsInputtingIntoThis(IBeltConveyorLinkable link, Rot4 r)
        {
            if (link is Building_BeltSplitter buildingBelt)
            {
                buildingBelt.outputLinks.TryGetValue(r.Opposite, out var output);
                return output is not null && output.Active;
            }
            return link.Rotation.Opposite == r;
        }


        // Utility fn for linking to belt link
        private bool PositionToRot4(IBeltConveyorLinkable link, out Rot4 r)
        {
            foreach (var d in Enumerable.Range(0, 4).Select(i => new Rot4(i)))
            {
                if (Position + d.FacingCell == link.Position)
                {
                    r = d;
                    return true;
                }
            }
            r = Rot4.Random;
            return false;
        }

        internal void RefreshBeltDirection(Building_BeltConveyor belt)
        {
            // Unlink would also discard the player's filter and priority for this side.
            incomingLinks.Remove(belt);
            Link(belt);
        }

        public override void Unlink(IBeltConveyorLinkable unlink)
        {
            incomingLinks.Remove(unlink);
            var tmpl = outputLinks.Where(kvp => kvp.Value.link == unlink)
                .Select(kvp => kvp.Key).ToList();
            foreach (var k in tmpl)
            {
                outputLinks.Remove(k);
            }
            UpdateGraphic();
        }
        public void AddOutgoingLink(Rot4 dir)
        {
            EnsureOutputLink(dir, true).Active = true;
        }

        // A player can configure a closed exit before enabling its flow.
        internal OutputLink EnsureOutputLink(Rot4 dir, bool open = false)
        {
            if (outputLinks.TryGetValue(dir, out var existing))
                return existing;
            var output = new OutputLink(this, Position + dir.FacingCell);
            outputLinks.Add(dir, output);
            if (open) UpdateGraphic();
            else output.Active = false;
            return output;
        }


        protected IEnumerable<IBeltConveyorLinkable> AllNearbyLinks()
        {
            return AllNearbyLinkables()
                .Where(b => (CanLinkTo(b) && b.CanLinkFrom(this))
                         || (CanLinkFrom(b) && b.CanLinkTo(this)));
        }

        protected IBeltConveyorLinkable BeltLinkableAt(IntVec3 location)
        {
            return location.GetThingList(Map)
                .OfType<IBeltConveyorLinkable>()
                .Where(b => CanLinkTo(b))
                .FirstOrDefault(b => b.CanLinkFrom(this));
        }

        protected override bool WorkInterruption(Thing _)
        {
            return false; // TODO: this would assume the working thing is spawned?
            // todo: should this happen if something takes the belt's item?
            //return this.IsUnderground ? false : !working.Spawned || working.Position != this.Position;
        }

        protected override bool TryStartWorking(out Thing target, out float workAmount)
        {
            target = null;
            workAmount = 0f;
            return false;
        }

        public override bool CanLinkTo(IBeltConveyorLinkable otherBeltLinkable, bool checkPosition = true)
        {
            // First test: level (e.g., Ground vs Underground):
            bool flag = false;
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
            // Allow to link in any direction (including backwards, yes - who knows what direction will be appropriate?):
            return Position.IsNextTo(otherBeltLinkable.Position);
        }
        public override bool CanLinkFrom(IBeltConveyorLinkable otherBeltLinkable, bool checkPosition = true)
        {
            // First test: level (e.g., Ground vs Underground):
            bool flag = false;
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
            // Allow links from any direction (including backwards, yes)
            return Position.IsNextTo(otherBeltLinkable.Position);
        }
        public override bool HasLinkWith(IBeltConveyorLinkable otherBelt)
        {
            return incomingLinks.Contains(otherBelt) ||
                outputLinks.Any(kvp => kvp.Value.link == otherBelt);
        }

        //TODO: this is all probably wrong?
        public new static bool CanDefSendToRot4AtLevel(ThingDef def, Rot4 defRotation,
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
            return true;
        }
        /*public static IEnumerable<Rot4> AllRot4DefCanSendToAtLevel(ThingDef def, Rot4 defRotation,
            ConveyorLevel level) {
            if (level == ConveyorLevel.Underground &&
                 def.GetModExtension<ModExtension_Conveyor>().underground)
                yield return new Rot4(defRotation.AsInt);
        }*/
        public new static bool CanDefReceiveFromRot4AtLevel(ThingDef def, Rot4 defRotation,
                      Rot4 queryRotation, ConveyorLevel queryLevel)
        {
            if ((queryLevel == ConveyorLevel.Ground &&
                 def.GetModExtension<ModExtension_Conveyor>()?.underground != true)
                || (queryLevel == ConveyorLevel.Underground &&
                    def.GetModExtension<ModExtension_Conveyor>()?.underground == true))
                return true;
            return false;
        }
        /// <summary> /////////////////////////////////////////////////////////////////
        /// A class to handle each output link, with filters, knowing belts, etc.
        /// </summary>
        public class OutputLink : IExposable
        {
            public OutputLink(Building_BeltSplitter parent, IBeltConveyorLinkable link)
                  : this(parent, link.Position)
            {
                this.link = link;
            }
            public OutputLink(Building_BeltSplitter parent, IntVec3 pos)
            {
                this.parent = parent;
                link = null;
                position = pos;
                // TODO: any way to make filter null unless it's actually needed?
                //   maybe not?
                filter = new ThingFilter();
                filter.SetAllowAll(ThingFilterHelper.FilterConfigParentNoAnimalNoPlants);
            }
            // ReSharper disable once UnusedMember.Global
            public OutputLink()
            {
                // This is used purely so ExposeData can create these things
                //   when loading a saved game.
                // Do not actually use this constructor.
            }
            internal OutputLink(Thing owner, Rot4 direction)
            {
                Rebind(owner, direction);
                active = false;
            }

            internal void Rebind(Thing owner, Rot4 direction)
            {
                parent = owner;
                position = owner.Position + direction.FacingCell;
                link = null;
                BlockedByInput = false;
            }

            public void ExposeData()
            {
                Scribe_Values.Look(ref Priority, "PRFB_priority", DirectionPriority.Normal);
                //TODO: only write filter if it's actually interesting?
                Scribe_Deep.Look(ref filter, "PRFBSL_filter", Array.Empty<object>());
                Scribe_References.Look(ref link, "PRFBSL_link");
                Scribe_Values.Look(ref active, "PRFBSL_active");
                Scribe_Values.Look(ref position, "PRFBSL_position");
                Scribe_References.Look(ref parent, "PRFBSL_parent", false);
            }
            [Unsaved] internal bool BlockedByInput;
            public bool Active
            {
                get => active && !BlockedByInput;
                set
                {
                    if (active == value) return;
                    active = value;
                    if (parent is Building_BeltSplitter splitter)
                    {
                        splitter.UpdateGraphic();
                        if (splitter.Spawned) splitter.InvalidateConnections(splitter.Map);
                    }
                }
            }
            public bool Allows(Thing t)
            {
                return Active && (filter == null || filter.Allows(t));
            }
            public bool IsValidOutputLinkFor(Thing t)
            {
                if (!Allows(t))
                {
                    Debug.Message(Debug.Flag.Conveyors,
                          "        IsValidOutputLinkFor: " + t + " is not allowed at " + position);
                    return false;
                }
                Debug.Message(Debug.Flag.Conveyors,
                    link != null ?
                      ("        IsValidOutputLinkFor: Testing if link " + link + " can accept " + t) :
                      ("        IsValidOutputLinkFor: Testing for storage blockers for " + t + " at " + position));
                if (link != null) return link.CanAcceptNow(t);
                return PlaceThingUtility.CanPlaceAt(position,
                                            parent.Map, t);
            }
            /// <summary>Like <see cref="IsValidOutputLinkFor"/>, but keeps the place on a belt until the stack arrives.</summary>
            internal bool TryClaim(Thing t, int arrival) =>
                link is Building_BeltConveyor belt && parent is Building_BeltSplitter table
                    ? Allows(t) && belt.TryClaim(table, t, arrival)
                    : IsValidOutputLinkFor(t);
            public bool TryPlace(Thing thing)
            {
                // Try to send to another conveyor first:
                // コンベアある場合、そっちに流す.
                if (link != null)
                {
                    Debug.Message(Debug.Flag.Conveyors, "" + this + ": found " + link +
                                                        "; going to try passing it along");
                    if ((link as IPRF_Building).AcceptsThing(thing, (Building_BeltSplitter)parent))
                    {
                        Debug.Message(Debug.Flag.Conveyors, "" + this +
                                      ": and successfully passed it to " + link);
                        return true;
                    }
                }
                else
                {// if no conveyor, place if can
                    Debug.Message(Debug.Flag.Conveyors, "" + this + ": trying to place directly:");
                    if (parent is Building_BeltSplitter { IsUnderground: false } splitter && splitter.PRFTryPlaceThing(thing,
                        position, parent.Map))
                    {
                        Debug.Message(Debug.Flag.Conveyors, "" + this + "Successfully placed!");
                        return true;
                    }
                }
                return false;
            }
            public void CopyAllowancesFrom(ThingFilter o)
            {
                Filter.CopyAllowancesFrom(o);
            }

            internal ThingFilter Filter
            {
                get
                {
                    if (filter == null)
                    {
                        filter = new ThingFilter();
                        filter.SetAllowAll(ThingFilterHelper.FilterConfigParentNoAnimalNoPlants);
                    }
                    return filter;
                }
            }

            public void DoThingFilterConfigWindow(Rect r, ThingFilterUI.UIState uIState) =>
                ThingFilterUI.DoThingFilterConfigWindow(r, uIState, Filter, ThingFilterHelper.FilterConfigParentNoAnimalNoPlants);
            public IBeltConveyorLinkable link;
            public DirectionPriority Priority = DirectionPriority.Normal;
            private ThingFilter filter;
            private bool active = true;
            private IntVec3 position = IntVec3.Invalid;
            private Thing parent;
        }
    }
    public static class StupidCSharpStaticClassRequirements
    {
        public static bool IsNextTo(this IntVec3 one, IntVec3 two)
        {
            int t;
            if (one.x == two.x)
            {
                t = one.z - two.z;
                return t is 1 or -1;
            }
            if (one.z == two.z)
            {
                t = one.x - two.x;
                return t is 1 or -1;
            }
            return false;
        }
    }
}
