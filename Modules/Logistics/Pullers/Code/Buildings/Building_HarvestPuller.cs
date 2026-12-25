using RimWorld;
using System.Linq;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    // ReSharper disable once UnusedType.Global
    public class Building_HarvestPuller : Building_ItemPuller
    {
        private IntVec3 harvestSource = IntVec3.Invalid;
        private MagneticField field;
        private Vector4 motion;
        private bool holding;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            ShowProgressBar = false;
            field.Clear();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            // Split-off units have no map position. Keep only their origin, never a second cargo.
            if (State == WorkingState.Working)
                Scribe_Values.Look(ref harvestSource, "rfeHarvestSource", IntVec3.Invalid);
        }

        protected override Thing TargetThing()
        {
            var zone = (Position + Rotation.Opposite.FacingCell).GetZone(Map);
            //Only allow Zones that are for growing
            if (zone is not IPlantToGrowSettable) return null;

            var scan = new StockReservations.Scan(Map);
            var target = zone.AllContainedThings
                .Where(t => t.def.category == ThingCategory.Item)
                .Where(t => !t.IsForbidden(Faction.OfPlayer) || TakeForbiddenItems)
                .Where(t => settings.AllowedToAccept(t))
                .FirstOrDefault(t => !IsLimit(t) && Portion(t) > 0 && pickupWait.Available(ref scan, t));

            if (target is null || StockReservations.Busy(Map, target)) return null;
            harvestSource = target.Position;
            // SplitOff ensures any item-removal effects happen:
            return target.SplitOff(Portion(target));
        }

        protected override void ScheduleFinish(int ticks)
        {
            base.ScheduleFinish(ticks);
            // StartWork runs one tick after selection. Placing is due one tick after FinishWork.
            int age = ElapsedWorkTicks;
            motion = TransitDisplay.Start(Find.TickManager.TicksGame - age, 0, 1f / (age + ticks + 1));
            field.Clear();
        }

        protected override void Reset()
        {
            base.Reset();
            field.Clear();
            motion = default;
            harvestSource = IntVec3.Invalid;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (!Spawned) return;
            // On a blocked output keep showing the actual pending stack without restarting the field.
            bool stopped = !ArmPowered || PlacementFailed || (State == WorkingState.Placing && motion.z == 0);
            if (MachineView.Replaces(this))
            {
                TransitDisplay.PublishClock();
                MachineView.Renderer.DrawMagnet(this, new()
                {
                    Item = ArmCargo is { Destroyed: false } held ? held : null, Powered = ArmPowered, Held = stopped,
                    Source = (harvestSource.InBounds(Map) ? harvestSource : InputCell).ToVector3Shifted(),
                    Progress = stopped ? 1 : Mathf.Clamp01(motion.y + motion.z * Mathf.Max(0, TransitDisplay.Elapsed(motion)))
                });
                return;
            }
            if (ArmCargo is not { Destroyed: false } cargo) return;
            if (!field.Prepared || holding != stopped)
            {
                holding = stopped;
                var cell = harvestSource.InBounds(Map) ? harvestSource : InputCell;
                var source = cell.ToVector3Shifted() - drawLoc;
                var exit = Rotation.FacingCell;
                var output = OutputCell();
                bool belt = output.InBounds(Map) && output.GetFirst<Building_BeltConveyor>(Map) != null;
                field.Prepare(cargo, Rotation, source, holding ? TransitDisplay.Fixed(1) : motion,
                    output: new Vector4(exit.x, exit.z, belt ? .75f : 0, holding ? 2 : 1));
            }
            field.Draw(drawLoc);
        }
    }
}
