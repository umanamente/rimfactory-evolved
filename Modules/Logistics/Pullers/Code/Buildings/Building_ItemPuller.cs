using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using UnityEngine;

namespace ProjectRimFactory.AutoMachineTool
{
    public class Building_ItemPuller : Building_BaseLimitation<Thing>, IStorageSetting, IStoreSettingsParent
    {
        public Building_ItemPuller()
        {
            outputToEntireStockpile = true;
        }

        private bool active = false;
        protected bool TakeForbiddenItems = true;
        protected bool takeSingleItems = false;
        public override Graphic Graphic => def.GetModExtension<ModExtension_Graphic>()?.GetByName(GetGraphicName()) ?? base.Graphic;
        private const float DefaultWorkAmount = 120f;

        private string GetGraphicName()
        {
            string name = null;
            if (OutputSides)
            {
                name += right ? "Right" : "Left";
            }
            if (active)
            {
                name += "Working";
            }
            return name;
        }

        public bool StorageTabVisible => true;

        public StorageSettings settings;

        public StorageSettings GetStoreSettings() => settings ??= DefaultFilter(def);

        internal static StorageSettings DefaultFilter(ThingDef def)
        {
            var filter = new StorageSettings();
            if (def.building?.fixedStorageSettings is { } defaults) filter.CopyFrom(defaults);
            return filter;
        }

        public StorageSettings GetParentStoreSettings() => def.building?.fixedStorageSettings;

        protected StorageSettings storageSettings;
        public StorageSettings StorageSettings => storageSettings;

        private bool right = false;
        // Rotation stores the intake in the original save format. Only a non-native bend needs an extra field.
        private int outputOffset = -1;
        private int releaseTick = -1;
        internal static bool IsArmDef(ThingDef def) => def.uiIconPath?.StartsWith("Transit/Arm", System.StringComparison.Ordinal) == true;
        internal bool IsArm => IsArmDef(def);
        internal Rot4 IntakeSide => Rotation.Opposite;
        internal ArmRoute Route => ArmRoute.FromFacing(Rotation.AsInt, outputOffset, OutputSides, right);
        internal Rot4 DeliverySide => new(Route.Output);

        // Commit the two ends together, including a complete reversal.
        internal void SetRoute(Rot4 intake, Rot4 delivery)
        {
            if (!IsArm || !Spawned || intake == delivery) return;
            if (intake != IntakeSide)
            {
                CancelStockpileSearch();
                Rotation = intake.Opposite;
            }
            int offset = new ArmRoute(intake.AsInt, delivery.AsInt).Bend;
            if (OutputSides && (offset == 1 || offset == 3)) right = offset == 1;
            outputOffset = offset == TransitMotion.DefaultOutput(OutputSides, right) ? -1 : offset;
            Transit?.Changed();
        }
        public override void DrawExtraSelectionOverlays()
        {
            if (Find.WindowStack.WindowOfType<ExtractionWindow>() == null &&
                (!IsArm || Find.WindowStack.WindowOfType<RouteWindow>() == null))
                base.DrawExtraSelectionOverlays();
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!IsArm || !Spawned)
            {
                base.DrawAt(drawLoc, flip);
                return;
            }
            DrawTransportComps(drawLoc, flip);
        }

        internal Thing ArmCargo => State == WorkingState.Working ? Working :
            State == WorkingState.Placing && Products.Count > 0 ? Products[0] : null;
        internal bool ArmPowered => active && MotorPowered;
        internal bool PortPickup { get; private set; }

        internal bool ExtractionEnabled
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                Transit?.Changed();
            }
        }

        internal bool ExtractForbidden
        {
            get => TakeForbiddenItems;
            set => TakeForbiddenItems = value;
        }

        internal Vector4 ArmMotion(int tick)
        {
            if (ArmCargo != null)
            {
                if (State != WorkingState.Working || TotalWorkAmount <= 0)
                    return TransitDisplay.Fixed(1);
                return TransitDisplay.Start(tick, Mathf.Clamp01(1f - WorkLeft / TotalWorkAmount),
                    ArmPowered ? TransitRate / TotalWorkAmount : 0);
            }
            int age = tick - releaseTick;
            return releaseTick >= 0 && ArmPowered && age >= 0 && age < 12
                ? TransitDisplay.Start(tick, 1 - age / 12f, -1f / 12f) : TransitDisplay.Fixed(0);
        }

        public bool GetRight => right;

        private bool OutputSides => def.GetModExtension<ModExtension_Puller>()?.outputSides ?? false;

        protected override LookMode WorkingLookMode => LookMode.Deep; // despawned
        /// <summary>
        /// Whether the puller grabs a single item or the entire stack
        /// </summary>
        public bool TakeSingleItems { get => takeSingleItems; set => takeSingleItems = value; }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look<bool>(ref active, "active", false);
            Scribe_Values.Look<bool>(ref right, "right", false);
            if (IsArm)
            {
                Scribe_Values.Look(ref outputOffset, "rfeArmOutput", -1);
                if (Scribe.mode == LoadSaveMode.PostLoadInit && !TransitMotion.ValidOutput(outputOffset))
                    outputOffset = -1;
            }
            Scribe_Deep.Look(ref settings, "settings", new object[] { this });
            Scribe_Values.Look<bool>(ref TakeForbiddenItems, "takeForbidden", true);
            Scribe_Values.Look<bool>(ref takeSingleItems, "takeSingleItems", false);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            settings = GetStoreSettings(); // force init
            ForcePlace = false;
            if (IsArm)
            {
                ShowProgressBar = false;
                if (!respawningAfterLoad) ConstructionTransition.Created(this, map);
            }

            if (!respawningAfterLoad) Messages.Message("PRF.NeedToTurnOnPuller".Translate(),
                     this, MessageTypeDefOf.CautionInput);
        }

        protected override void Reset()
        {
            if (working != null)
            {
                if (!working.Spawned)
                {
                    if (!PlaceThingUtility.TryPlaceNear(working, Position, Map, p => p != Position))
                        Map.GetComponent<PRFMapComponent>().KeepProduct(this, working, Position);
                }
            }
            base.Reset();
        }

        protected override TargetInfo ProgressBarTarget()
        {
            return this;
        }


        private readonly record struct StockpileTarget(IntVec3 Cell, int StackId, int Index);
        private readonly GridSearchCursor<StockpileTarget> stockpileCursor = new();
        private StockpileTarget? pendingTarget;
        private int lastStockpileId = -1;
        private int lastStockpileCount;
        private IntVec3 lastInputCell;
        private TickWorkQueue deferredSearch;
        internal IntVec3 InputCell => Position + IntakeSide.FacingCell;
        private protected PickupWait pickupWait;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (pickupWait.HasCandidate && State == WorkingState.Ready && IsActive()) pickupWait.Draw(this);
        }

        protected virtual Thing TargetThing()
        {
            var input = InputCell;
            var map = Map;
            if (!input.InBounds(map)) return null;
            var scan = new StockReservations.Scan(map);
            Dictionary<ThingDef, bool> counted = ProductLimitation ? new() : null;

            bool Matches(Thing thing) => !thing.Destroyed && thing.stackCount > 0
                && (TakeForbiddenItems || !thing.IsForbidden(Faction.OfPlayer)) && settings.AllowedToAccept(thing)
                && !IsLimit(thing, counted)
                && pickupWait.Available(ref scan, thing);

            // Dispose the input enumerator before splitting a stack in its collection.
            var stock = new MachineStock(this);
            stock.Visit(input);
            var target = stock.WithPorts(input.AllThingsInCellForUse(map, false, true), settings.filter)
                .FirstOrDefault(Matches);
            if (target == null && input.GetZone(map) is Zone_Stockpile stockpile)
            {
                SelectStockpile(stockpile, input);
                if (pendingTarget is { } candidate && candidate.Cell.GetZone(map) == stockpile)
                {
                    var items = candidate.Cell.GetThingList(map);
                    target = candidate.Index < items.Count && items[candidate.Index].thingIDNumber == candidate.StackId
                        ? items[candidate.Index] : items.FirstOrDefault(item => item.thingIDNumber == candidate.StackId);
                    if (target != null && (!target.Spawned || target.Map != map || !Matches(target))) target = null;
                }
                pendingTarget = null;
                if (target == null)
                {
                    deferredSearch ??= Current.Game.GetComponent<PRFGameComponent>().DeferredSearch;
                    deferredSearch.Enqueue(AdvanceStockpileSearch);
                    return null;
                }
            }

            CancelStockpileSearch();
            if (target == null || !stock.CanTake(target)) return null;
            PortPickup = IsArm && stock.PortFor(target) != null;
            // The arm's shader carries the very same sprite out of the port.
            return stock.Take(target, takeSingleItems ? 1 : target.stackCount, animate: !PortPickup);
        }

        private bool AdvanceStockpileSearch(int limit)
        {
            if (!Spawned || State != WorkingState.Ready || !IsActive() || !InputCell.InBounds(Map)
                || InputCell.GetZone(Map) is not Zone_Stockpile stockpile)
            {
                CancelStockpileSearch();
                return false;
            }

            SelectStockpile(stockpile, InputCell);
            var map = Map;
            var scan = new StockReservations.Scan(map);
            Dictionary<ThingDef, bool> counted = ProductLimitation ? new() : null;
            var result = stockpileCursor.Advance(stockpile.cells.Count, limit, (cellIndex, itemIndex) =>
            {
                var cell = stockpile.cells[cellIndex];
                var items = cell.GetThingList(map);
                if (itemIndex >= items.Count) return default;
                var item = items[itemIndex];
                bool matches = item.def.category == ThingCategory.Item && item.stackCount > 0
                    && (TakeForbiddenItems || !item.IsForbidden(Faction.OfPlayer)) && settings.AllowedToAccept(item)
                    && !IsLimit(item, counted)
                    && pickupWait.Available(ref scan, item);
                return (true, matches, matches ? new StockpileTarget(cell, item.thingIDNumber, itemIndex) : default);
            }, out var target);
            if (result == SearchProgress.Found)
            {
                pickupWait = default;
                pendingTarget = target;
            }
            return result == SearchProgress.Pending;
        }

        private void SelectStockpile(Zone_Stockpile stockpile, IntVec3 input)
        {
            if (lastStockpileId == stockpile.ID && lastStockpileCount == stockpile.CellCount && lastInputCell == input) return;
            stockpileCursor.Reset();
            pendingTarget = null;
            lastStockpileId = stockpile.ID;
            lastStockpileCount = stockpile.CellCount;
            lastInputCell = input;
        }

        private void CancelStockpileSearch()
        {
            deferredSearch?.Cancel(AdvanceStockpileSearch);
            stockpileCursor.Reset();
            pendingTarget = null;
            lastStockpileId = -1;
        }

        protected override void ClearActions()
        {
            CancelStockpileSearch();
            base.ClearActions();
        }

        public override IntVec3 OutputCell()
        {
            if (IsArm) return Position + DeliverySide.FacingCell;
            return def.GetModExtension<ModExtension_Puller>().GetOutputCell(Position, Rotation, right);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
            {
                yield return g;
            }
            foreach (Gizmo g2 in StorageSettingsClipboard.CopyPasteGizmosFor(settings))
                yield return g2;
            yield return new ExtractionCommand(this);
            if (IsArm)
            {
                yield return new RouteCommand(this, Route);
            }
            else if (OutputSides)
            {
                yield return new Command_Action()
                {
                    action = () => right = !right,
                    defaultLabel = "PRF.AutoMachineTool.Puller.SwitchOutputSideLabel".Translate(),
                    defaultDesc = "PRF.AutoMachineTool.Puller.SwitchOutputSideDesc".Translate(),
                    icon = TexUI.RotRightTex,
                    defaultIconColor = Color.green
                };
            }
        }

        protected override bool IsActive()
        {
            return base.IsActive() && active;
        }

        protected override bool WorkInterruption(Thing _)
        {
            return false;
        }

        protected override bool TryStartWorking(out Thing target, out float workAmount)
        {
            workAmount = DefaultWorkAmount; // 120
            PortPickup = false;
            if (lastStockpileId == -1) pickupWait = default;
            target = TargetThing();
            if (target != null) pickupWait = default;
            if (target?.Spawned == true) target.DeSpawn();
            return target != null;
        }

        protected override bool FinishWorking(Thing working, out List<Thing> outputProducts)
        {
            // why do we need to create a *new* list???  Why not just append
            //   directly to this.products()??  It IS the C# object-oriented
            //   way (altho, if Nobo comes from a background where variables
            //   are immutable that might explain the choice?) Nevertheless,
            //   I will use and return the current instantiation of products
            Products.Append(working);
            outputProducts = Products;
            return true;
        }
        protected override void Placing()
        {
            // unforbid any items picked up before they are put down:
            if (!Products.NullOrEmpty())
            {
                foreach (var thing in Products)
                {
                    if (!StockReservations.Busy(Map, thing) && thing.IsForbidden(Faction.OfPlayer)) thing.SetForbidden(false);
                }
            }
            bool delivering = IsArm && State == WorkingState.Placing && !Products.NullOrEmpty();
            base.Placing();
            if (delivering && State == WorkingState.Ready) releaseTick = Find.TickManager.TicksGame;
        }
        public override bool AcceptsThing(Thing newThing, IPRF_Building giver)
        {
            if (State != WorkingState.Ready || StockReservations.Busy(Map, newThing)) return false;
            ClearActions();
            if (newThing.Spawned) newThing.DeSpawn();
            ForceStartWork(newThing, DefaultWorkAmount);
            return true;
        }

        public void Notify_SettingsChanged()
        {
            // Might allow us to cache StorageSettings
            // unsure about the potential gains / current load
        }
    }
}
