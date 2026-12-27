using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.SAL3;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Tools;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.CultivatorTools
{
    // ReSharper disable once UnusedType.Global
    public class Building_Cultivator : Building_SquareCellIterator
    {
        private CompOutputAdjustable compOutputAdjustable;
        private int seedFailure;
        private bool needsSeeds;
        private PickupWait pickupWait;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            MachineOverlay.DrawDelivery(this, needsSeeds && Find.TickManager.TicksGame - seedFailure <= TickRate * 2
                && GetComp<CompPowerTrader>()?.PowerOn != false && !pickupWait.Draw(this) ? MachineIssue.Seeds : MachineIssue.None);
        }

        public override void PostMake()
        {
            base.PostMake();
            compOutputAdjustable = GetComp<CompOutputAdjustable>();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            compOutputAdjustable = GetComp<CompOutputAdjustable>();
        }

        protected override int TickRate => CultivatorDefModExtension?.TickFrequencyDivisor ?? 200;

        protected override bool CellValidator(IntVec3 cell) => 
            base.CellValidator(cell) && Utilities.GetIPlantToGrowSettable(cell, Map) != null;

        protected override bool DoIterationWork(IntVec3 cell)
        {
            // Wait at this cell until the harvest leaves the machine.
            if (PatchStorageUtil.GetPRFMapComponent(Map).OutputBlocked(this)) return false;
            var plantToGrowSettable = Utilities.GetIPlantToGrowSettable(cell, Map);
            var plantDef = plantToGrowSettable.GetPlantDefToGrow();
            foreach (var thing in cell.GetThingList(Map))
            {
                if (thing is not Plant p) continue;
                if (StockReservations.Busy(Map, p)) return true;
                if (thing.def == plantDef)
                {
                    
                    if (p.Growth + 0.001f >= 1.00f)
                    {
                        //Harvests fully grown plants
                        CreatePlantProducts(p);
                        return false;
                    }
                    return true;
                }
                //Destroys foreign plants
                CreatePlantProducts(p);
                if (!p.Destroyed) p.Destroy();
                return false;
            }
            //If no plant of specified type, plants one
            if (plantDef != null && plantToGrowSettable.CanPlantRightNow())
            {
                TryPlantNew(cell, plantDef);
            }
            return true;
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            if(SeedsPleaseSupportActive)
            {
                //CommonColors.SeedsInputZone
                GenDraw.DrawFieldEdges(SeedsPleaseSupport.InputArea(this).Cells.ToList(),CommonColors.SeedsInputZone);
            }
            
        }

        private static bool SeedsPleaseSupportActive => ProjectRimFactory_ModComponent.ModSupport_SeedsPlease ||
                                                        ProjectRimFactory_ModComponent.ModSupport_SeedsPleaseLite;

        private static bool SeedLiteDualCropSupportActive =>
            ProjectRimFactory_ModComponent.ModSupport_SeedsPleaseLite ||
            ProjectRimFactory_ModComponent.ModSupport_VEF_DualCropExtension;
        
        private bool TryConsumeSeed(ThingDef seed)
        {
            pickupWait = default;
            var scan = new StockReservations.Scan(Map);
            var stock = new MachineStock(this);
            foreach (var cell in SeedsPleaseSupport.InputArea(this))
            {
                if (!cell.InBounds(Map)) continue;
                stock.Visit(cell);
                foreach (var item in cell.GetThingList(Map))
                {
                    if (item.def != seed || !pickupWait.Available(ref scan, item, TickRate * 2)) continue;
                    pickupWait = default;
                    item.SplitOff(1).Destroy();
                    return true;
                }
            }
            foreach (var item in stock.WithPorts([], only: seed))
            {
                if (!pickupWait.Available(ref scan, item, TickRate * 2) || !stock.CanTake(item)) continue;
                pickupWait = default;
                stock.Take(item, 1).Destroy();
                return true;
            }
            return false;
        }

        private void TryPlantNew(IntVec3 c, ThingDef plantDef)
        {
            if (!plantDef.CanEverPlantAt(c, Map, checkMapTemperature: false)
                || PlantUtility.AdjacentSowBlocker(plantDef, c, Map) != null
                || !PlantUtility.GrowthSeasonNow(c, Map, plantDef)
                || (!plantDef.plant.vacuumResistant && c.GetVacuum(Map) >= 0.5f)
                || Map.reservationManager.IsReserved(c) || Map.physicalInteractionReservationManager.IsReserved(c))
                return;

            if (SeedsPleaseSupportActive && plantDef.blueprintDef?.category == ThingCategory.Item)
            {
                needsSeeds = !TryConsumeSeed(plantDef.blueprintDef);
                if (needsSeeds)
                {
                    seedFailure = Find.TickManager.TicksGame;
                    return;
                }
            }
            GenPlace.TryPlaceThing(ThingMaker.MakeThing(plantDef), c, Map, ThingPlaceMode.Direct);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo baseGizmo in base.GetGizmos())
            {
                yield return baseGizmo;
            }
            yield return new Command_Action
            {
                action = MakeMatchingGrowZone,
                hotKey = KeyBindingDefOf.Misc2,
                defaultDesc = "CommandSunLampMakeGrowingZoneDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Growing"),
                defaultLabel = "CommandSunLampMakeGrowingZoneLabel".Translate()
            };
        }

        private void MakeMatchingGrowZone()
        {
            var designator = new Designator_ZoneAdd_Growing();
            designator.DesignateMultiCell(from tempCell in Iter.CellPattern
                                          let pos = tempCell + Position
                                          where designator.CanDesignateCell(pos).Accepted
                                          select pos);
        }

        private bool ForbiddenCells(IntVec3 cell)
        {
            // Not on self
            return cell != Position;
        }

        protected virtual void CreatePlantProducts(Plant p)
        {
            var num2 = p.YieldNow();
            if (num2 > 0)
            {
                var thing = ThingMaker.MakeThing(p.def.plant.harvestedThingDef, null);
                thing.stackCount = num2;
                Map.GetComponent<PRFMapComponent>().Deliver(this, thing, compOutputAdjustable.CurrentCell, ForbiddenCells);
            }
            if (SeedsPleaseSupportActive && p.def.blueprintDef != null)
            {
                SeedsPleaseSupport.CreatePlantSeeds(p, this, compOutputAdjustable.CurrentCell);
            }

            if (PRFGameComponent.PRF_StaticPawn == null) PRFGameComponent.GenStaticPawn();
            var collector = PRFGameComponent.PRF_StaticPawn;
            if (!SeedLiteDualCropSupportActive)
            {
                p.PlantCollected(collector, PlantDestructionMode.Chop);
                return;
            }

            var state = ReflectionUtility.MapIndexOrState;
            var previousMap = state.GetValue(collector);
            var previousPosition = collector.Position;
            try
            {
                collector.Position = compOutputAdjustable.CurrentCell;
                state.SetValue(collector, state.GetValue(this));
                p.PlantCollected(collector, PlantDestructionMode.Chop);
            }
            finally
            {
                state.SetValue(collector, previousMap);
                collector.Position = previousPosition;
            }
        }

        public override string DescriptionDetailed => base.DescriptionDetailed + " " +
            (SeedsPleaseSupportActive ? "CultivatorTools_SeedsPleaseActiveDesc".Translate() : "CultivatorTools_SeedsPleaseInactiveDesc".Translate());

        public override string DescriptionFlavor => base.DescriptionFlavor + " " +
            (SeedsPleaseSupportActive ? "CultivatorTools_SeedsPleaseActiveDesc".Translate() : "CultivatorTools_SeedsPleaseInactiveDesc".Translate());
    }

    public class DefModExtension_DoneBehavior : DefModExtension
    {
        public bool hauling = false;
    }

}
