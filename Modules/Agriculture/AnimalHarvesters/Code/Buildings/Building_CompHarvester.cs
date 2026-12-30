using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation
{
    public abstract class Building_CompHarvester : Building_Storage, IPowerSupplyMachineHolder
    {
        private static readonly PropertyInfo ResourceAmount = typeof(CompHasGatherableBodyResource).GetProperty("ResourceAmount", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly PropertyInfo ResourceDef = typeof(CompHasGatherableBodyResource).GetProperty("ResourceDef", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo Fullness = typeof(CompHasGatherableBodyResource).GetField("fullness", BindingFlags.NonPublic | BindingFlags.Instance);
        
        private CompPowerTrader compPowerTrader;
        private CompOutputAdjustable compOutputAdjustable;
        private CompPowerWorkSetting compPowerWorkSetting;
        [Unsaved] internal int FeedSampleTick = -1;
        [Unsaved] internal float FeedSample;
        private readonly List<HarvestTool> tools = new();
        private int harvestTick;
        private (float range, IRangeCells shape, Rot4 rotation) lastZone;

        protected bool Powered => compPowerTrader.PowerOn;

        private IntVec3 OutputCell(Pawn pawn)
        {
            return compOutputAdjustable?.CurrentCell ?? pawn.Position;
        }
        
        protected IEnumerable<IntVec3> ScannerCells => compPowerWorkSetting?.GetRangeCells() ?? this.OccupiedRect().ExpandedBy(1).Cells;

        // Upper right port in cells. The other side is mirrored about the building center.
        protected virtual Vector2 UpperSocket => new(.68f, 0f);

        private (float, IRangeCells, Rot4) Zone => compPowerWorkSetting == null ? default :
            (compPowerWorkSetting.GetRange(), compPowerWorkSetting.RangeShape, compPowerWorkSetting.RangeTypeRot);

        internal bool InHarvestRange(IntVec3 cell) => compPowerWorkSetting == null
            ? this.OccupiedRect().ExpandedBy(1).Contains(cell)
            : ScannerCells.Contains(cell);

        private void StartTool(Pawn pawn, CompHasGatherableBodyResource comp, ThingDef product)
        {
            // Route each actual yield separately, including animals with multiple resources.
            // Other gatherable components keep their normal collection behavior.
            var tick = Find.TickManager.TicksGame;
            var (right, upper, lower) = Skins.SkinLayers.Of(def)?.Sockets ?? (UpperSocket.x, UpperSocket.y, -.40f);
            var delta = pawn.Position.ToVector3Shifted() - DrawPos;
            var socket = new Vector3(delta.x < 0 ? -right : right, 0, delta.z < 0 ? lower : upper);
            HarvestTool tool = comp switch
            {
                CompShearable => new ShearArm(this, pawn, tick, socket),
                CompMilkable => new MilkHose(this, pawn, tick, socket, MilkingFluidDef.ColorFor(product)),
                _ => null
            };
            if (tool == null) return;
            if (tools.Count == 0)
            {
                harvestTick = tick;
                lastZone = Zone;
            }
            tools.Add(tool);
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (Spawned) FeedRack.Draw(drawLoc, this);
            if (tools.Count == 0) return;
            int age = Find.TickManager.TicksGame - harvestTick;
            if (age < 0 || age >= ShearMotion.Duration || !Powered)
            {
                tools.Clear();
                return;
            }
            var zone = Zone;
            bool changed = !lastZone.Equals(zone);
            lastZone = zone;
            foreach (var tool in tools) tool.Draw(drawLoc, this, age, changed);
        }

        public override void Notify_ReceivedThing(Thing newItem)
        {
            FeedSampleTick = -1;
            base.Notify_ReceivedThing(newItem);
        }

        public override void Notify_LostThing(Thing newItem)
        {
            FeedSampleTick = -1;
            base.Notify_LostThing(newItem);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            FeedSampleTick = -1;
            tools.Clear();
            base.DeSpawn(mode);
        }

        public IPowerSupplyMachine RangePowerSupplyMachine => GetComp<CompPowerWorkSetting>();

        protected abstract bool CompValidator(CompHasGatherableBodyResource comp);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            compPowerTrader = GetComp<CompPowerTrader>();
            compOutputAdjustable  = GetComp<CompOutputAdjustable>();
            compPowerWorkSetting  = GetComp<CompPowerWorkSetting>();
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            MachineOverlay.DrawDelivery(this);
        }

        public override void TickRare()
        {
            tools.Clear();
            base.TickRare();
            if (!Spawned) return;
            var delivery = Map.GetComponent<PRFMapComponent>();
            // The animals keep their wool and milk while the output is blocked.
            if (!Powered || delivery.OutputBlocked(this)) return;
            foreach (var pawn in (from cell in ScannerCells
                                where cell.InBounds(Map)
                                from pawn in cell.GetThingList(Map).OfType<Pawn>()
                                where pawn.Faction == Faction.OfPlayer && !StockReservations.Busy(Map, pawn)
                                select pawn).ToList())
            {
                foreach (var comp in (from comp in pawn.AllComps.OfType<CompHasGatherableBodyResource>()
                                                                where CompValidator(comp)
                                                                select comp).ToList())
                {
                    var amount = GenMath.RoundRandom((int)ResourceAmount.GetValue(comp, null) * comp.Fullness);
                    if (amount == 0) continue;
                    var resource = (ThingDef)ResourceDef.GetValue(comp, null);
                    while (amount > 0)
                    {
                        var num = Mathf.Clamp(amount, 1, resource.stackLimit);
                        amount -= num;
                        var thing = ThingMaker.MakeThing(resource);
                        thing.stackCount = num;
                        delivery.Deliver(this, thing, OutputCell(pawn));
                    }
                    Fullness.SetValue(comp, 0f);
                    StartTool(pawn, comp, resource);
                }
            }
        }
    }
}
