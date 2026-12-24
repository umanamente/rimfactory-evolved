using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Storage.Editables;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.Storage
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class Building_MassStorageUnitPowered : Building_MassStorageUnit, IClearableStorage
    {
        private CompPowerTrader compPowerTrader;

        private readonly StorageClearing clearing;
        StorageClearing IClearableStorage.Clearing => clearing;

        public Building_MassStorageUnitPowered() => clearing = new StorageClearing(this);

        public override void PostMake()
        {
            base.PostMake();
            compPowerTrader = GetComp<CompPowerTrader>();
        }

        public override bool Powered => compPowerTrader?.PowerOn ?? false;

        protected override int MaxNumberItemsInternal => (ModExtensionCrate?.limit ?? int.MaxValue);

        protected override bool CanStoreMoreItems => (Powered) && Spawned && !clearing.Ordered &&
                                                     (ModExtensionCrate == null || StoredItemsCount + PendingIntakeCount < MaxNumberItemsInternal);
        public override bool CanReceiveIO => base.CanReceiveIO && Powered && Spawned;

        public override bool ForbidPawnInput => ForbidPawnAccess || !pawnAccess || !CanStoreMoreItems;

        public override bool ForbidPawnOutput => ForbidPawnAccess || !pawnAccess;

        public float ExtraPowerDraw => StoredItems.Count * (float)Common.MachineNumbers.StoragePowerPerStack;

        private bool pawnAccess = true;
        internal bool? PortPanelAccess
        {
            get => ForbidPawnAccess ? null : pawnAccess;
            set { if (!ForbidPawnAccess && value.HasValue) pawnAccess = value.Value; }
        }
        private readonly StorageStackMerger<Thing, ThingDef> partialStacks = new();

        public override void Notify_ReceivedThing(Thing newItem)
        {
            base.Notify_ReceivedThing(newItem);
            UpdatePowerConsumption();
        }
        public override void Notify_LostThing(Thing newItem)
        {
            base.Notify_LostThing(newItem);
            UpdatePowerConsumption();
        }

        private void UpdatePowerConsumption()
        {
            compPowerTrader ??= GetComp<CompPowerTrader>();
            FridgePowerPatchUtil.UpdatePowerDraw(this, compPowerTrader);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            clearing.ExposeData();
            Scribe_Values.Look(ref pawnAccess, "pawnAccess", true);
            compPowerTrader ??= GetComp<CompPowerTrader>();
        }

        protected override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            switch (signal)
            {
                case "PowerTurnedOn":
                    RefreshStorage();
                    break;
            }
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned) return;
            if (this.IsHashIntervalTick(60))
            {
                if (Powered && !GravshipTransfer.Landing && !GravshipTransfer.Departing)
                    MergeStoredStacks();
                UpdatePowerConsumption();
            }
        }

        private void MergeStoredStacks()
        {
            CollectPartialStacks(partialStacks);
            partialStacks.Merge(CanMergeStack, static (target, source) => target.TryAbsorbStack(source, true));
        }

        private bool CanMergeStack(Thing item)
        {
            return item.Spawned && item.stackCount > 0 && item.stackCount < item.def.stackLimit &&
                   item.GetSlotGroup()?.parent == this && !item.IsForbidden(Faction.OfPlayer) &&
                   !StockReservations.Busy(Map, item);
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            compPowerTrader ??= GetComp<CompPowerTrader>();
            RefreshStorage();
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Prefs.DevMode)
            {
                yield return new Command_Action()
                {
                    defaultLabel = "DEBUG: Debug actions",
                    action = () =>
                    {
                        Find.WindowStack.Add(new FloatMenu([..DebugActions()]));
                    }
                };
            }

            if (!ForbidPawnAccess && !(CanUseIOPort && Find.Selector.SingleSelectedThing == this))
            {
                yield return new UI.PawnAccessCommand(() => pawnAccess, () => pawnAccess = !pawnAccess);
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            StorageClearings.On(Map).Deregister(clearing);
            base.DeSpawn(mode);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            StorageClearings.On(map).Register(clearing);
        }

        protected virtual IEnumerable<FloatMenuOption> DebugActions()
        {
            yield return new FloatMenuOption("Update power consumption", UpdatePowerConsumption);
            yield return new FloatMenuOption("Log item count", () => Log.Message(StoredItemsCount.ToString()));
        }

        protected override string GetUIThingLabel()
        {
            if ((def.GetModExtension<DefModExtension_Crate>()?.limit).HasValue)
            {
                return "PRFCrateUIThingLabel".Translate(StoredItemsCount, ModExtensionCrate.limit);
            }

            return base.GetUIThingLabel();
        }

        public override string GetITabString(int itemsSelected)
        {
            if ((ModExtensionCrate?.limit).HasValue)
            {
                return "PRFItemsTabLabel_Crate".Translate(StoredItemsCount, ModExtensionCrate!.limit, itemsSelected);
            }

            return base.GetITabString(itemsSelected);
        }
    }
}
