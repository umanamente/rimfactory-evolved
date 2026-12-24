using ProjectRimFactory.Storage.Editables;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Storage
{
    // ReSharper disable once UnusedType.Global
    public class Building_ColdStoragePowered : Building_ColdStorage
    {
        private CompPowerTrader compPowerTrader;

        public override bool Powered => compPowerTrader?.PowerOn ?? false;

        protected override bool CanStoreMoreItems => (Powered) && Spawned &&
                                                     (ModExtensionCrate == null || StoredItemsCount < MaxNumberItemsInternal);
        public override bool CanReceiveIO => base.CanReceiveIO && Powered && Spawned;

        private bool pawnAccess = true;
        internal bool? PortPanelAccess
        {
            get => ForbidPawnAccess ? null : pawnAccess;
            set { if (!ForbidPawnAccess && value.HasValue) pawnAccess = value.Value; }
        }

        private void UpdatePowerConsumption()
        {
            compPowerTrader ??= GetComp<CompPowerTrader>();
            compPowerTrader.PowerOutput = -Common.MachineNumbers.StoragePowerPerStack * StoredItemsCount;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref pawnAccess, "pawnAccess", true);
            compPowerTrader ??= GetComp<CompPowerTrader>();
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned) return;
            if (this.IsHashIntervalTick(60))
            {
                UpdatePowerConsumption();
            }
            // Verse.Thing.DoTick ticks the contents through IThingHolder after this method.
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            compPowerTrader ??= GetComp<CompPowerTrader>();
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
                        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>(DebugActions())));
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
            if (mode == DestroyMode.Deconstruct)
            {
                if (def.GetModExtension<DefModExtension_Crate>()?.destroyContainsItems ?? false)
                {
                    StoredItems.Where(t => !t.Destroyed).ToList().ForEach(x => x.Destroy());
                }
            }
            base.DeSpawn(mode);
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
                return "PRFCrateUIThingLabel".Translate(StoredItemsCount, def.GetModExtension<DefModExtension_Crate>().limit);
            }

            return base.GetUIThingLabel();
        }

        public override string GetITabString(int itemsSelected)
        {
            if ((def.GetModExtension<DefModExtension_Crate>()?.limit).HasValue)
            {
                return "PRFItemsTabLabel_Crate".Translate(StoredItemsCount, def.GetModExtension<DefModExtension_Crate>().limit, itemsSelected);
            }

            return base.GetITabString(itemsSelected);
        }

        public override void PostMake()
        {
            base.PostMake();
            compPowerTrader = GetComp<CompPowerTrader>();
            thingOwner ??= new ThingOwner<Thing>(this);
        }
    }
}
