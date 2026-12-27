using System.Collections;
using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Machines without a buffer hand their products to the belt at the output and wait while it is full.
    private void ProductsOntoBelts()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // The line hands on one stack in 100 ticks. The XL cultivator cuts four plants with 22 corn each in that time.
        PrepareMap(terrain: TerrainDefOf.Soil);
        var corn = ThingDef.Named("Plant_Corn");
        var grain = corn.plant.harvestedThingDef;
        var (farm, line) = Farm();
        int grown = CornField(farm, corn);
        int delivered = 0, spilled = 0;
        for (int i = 0; i < 20000; i++)
        {
            Advance(1);
            if (i % 100 == 0) delivered += TakeFromEnd(grain);
            if (i % 20 == 0) spilled = Math.Max(spilled, OnFloor(grain));
        }
        int left = CornLeft(corn);
        Check(left == 0, $"The XL cultivator harvests the whole field, plants left={left}");
        Check(spilled == 0, $"No corn lies under or beside the belt, most seen={spilled}");
        Check(delivered == grown * 22, $"The belt delivers all corn of {grown} plants: {delivered}");

        // A belt that is switched off.
        PrepareMap(terrain: TerrainDefOf.Soil);
        (farm, line) = Farm();
        grown = CornField(farm, corn);
        foreach (var belt in line) belt.GetComp<CompPowerTrader>().PowerOn = false;
        foreach (var belt in line) belt.GetComp<CompFlickable>()?.DoFlick();
        Advance(1500);
        left = CornLeft(corn);
        int held = (grown - left) * 22;
        Check(OnFloor(grain) == 0 && left < grown, $"A belt without power gets nothing and the floor stays empty, plants cut={grown - left}");
        Advance(1500);
        Check(CornLeft(corn) == left, $"The cultivator waits and leaves the plants alone, plants left={CornLeft(corn)}");
        // Another output cell frees the machine.
        SetOutput(farm, farm.Position + IntVec3.West);
        farm.GetComp<CompFlickable>().SwitchIsOn = false;
        Advance(120);
        Check(OnFloor(grain) >= held && OnFloor(grain) % 22 == 0, $"Another output cell receives the waiting corn: {OnFloor(grain)} of {held}");

        // The product of a removed machine does not stay behind.
        PrepareMap(terrain: TerrainDefOf.Soil);
        (farm, line) = Farm();
        grown = CornField(farm, corn);
        foreach (var belt in line) belt.GetComp<CompFlickable>()?.DoFlick();
        foreach (var belt in line) belt.GetComp<CompPowerTrader>().PowerOn = false;
        Advance(1500);
        held = (grown - CornLeft(corn)) * 22;
        farm.Destroy();
        Advance(120);
        Check(held > 0 && OnFloor(grain) == held, $"A removed cultivator leaves its corn on the floor: {OnFloor(grain)} of {held}");

        foreach (var name in new[] { "PRF_DeepQuarry_mkI", "PRF_Shearer", "PRF_Milker", "PRF_GenericAnimalHarvester" })
        {
            PrepareMap();
            var machine = (Building)Place(name, At(0, 0));
            var output = new IntVec3(machine.OccupiedRect().maxX + 1, 0, machine.OccupiedRect().CenterCell.z);
            SetOutput(machine, output);
            var belt = EastBelt(output);
            if (name == "PRF_DeepQuarry_mkI")
                machine.GetType().GetMethod("GenerateChunk", any).Invoke(machine, null);
            else
            {
                var animal = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                    DefDatabase<PawnKindDef>.GetNamed(name == "PRF_Milker" ? "Cow" : "Alpaca"), Faction.OfPlayer,
                    fixedGender: Gender.Female, fixedBiologicalAge: 5));
                GenSpawn.Spawn(animal, machine.OccupiedRect().ExpandedBy(1).EdgeCells.First(c => c.x < machine.Position.x && c.Standable(map)), map);
                foreach (var comp in animal.AllComps.OfType<CompHasGatherableBodyResource>())
                    typeof(CompHasGatherableBodyResource).GetField("fullness", any).SetValue(comp, 1f);
                machine.TickRare();
                animal.Destroy();
            }
            var under = output.GetThingList(map).FirstOrDefault(t => t.def.category == ThingCategory.Item);
            Check(belt.Carrying() != null && under == null,
                $"{name} puts its product on the belt: belt={belt.Carrying()?.LabelCap ?? "empty"} floor={under?.LabelCap ?? "empty"}");
            belt.Carrying().Destroy();
        }

        (Building Machine, Building_BeltConveyor[] Line) Farm()
        {
            var machine = (Building)Place("PRF_OldTypeCultivator_Xl", At(0, 0));
            SetOutput(machine, At(1, 0));
            return (machine, Enumerable.Range(1, 14).Select(x => EastBelt(At(x, 0))).ToArray());
        }

        int CornField(Building machine, ThingDef crop)
        {
            var zone = new Zone_Growing(map.zoneManager);
            map.zoneManager.RegisterZone(zone);
            foreach (var cell in CellRect.CenteredOn(machine.Position, 11))
                if (cell.z != machine.Position.z) zone.AddCell(cell);
            zone.SetPlantDefToGrow(crop);
            zone.allowSow = false;
            foreach (var cell in zone.Cells) ((Plant)GenSpawn.Spawn(crop, cell, map)).Growth = 1f;
            return zone.Cells.Count;
        }

        int CornLeft(ThingDef crop) => map.listerThings.ThingsOfDef(crop).Count;

        // The line drops its load in the cell behind the last belt. That corn counts as delivered.
        int OnFloor(ThingDef def) => map.listerThings.ThingsOfDef(def)
            .Where(t => t.Spawned && t.Position != At(15, 0)).Sum(t => t.stackCount);

        int TakeFromEnd(ThingDef def)
        {
            if (At(15, 0).GetThingList(map).FirstOrDefault(t => t.def == def) is not { } load) return 0;
            int count = load.stackCount;
            load.Destroy();
            return count;
        }

        Building_BeltConveyor EastBelt(IntVec3 cell)
        {
            Place("PowerConduit", cell);
            var belt = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named("PRF_Conveyor_Simple_I"));
            belt.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(belt, cell, map, Rot4.East);
            belt.GetComp<CompPowerTrader>().PowerOn = true;
            return belt;
        }

        void SetOutput(Building machine, IntVec3 cell)
        {
            var output = machine.GetComp<CompOutputAdjustable>();
            var cells = ((IEnumerable)typeof(CompOutputAdjustable).GetField("possibleOutputs", any).GetValue(output)).Cast<IntVec3>().ToList();
            typeof(CompOutputAdjustable).GetField("index", any).SetValue(output, cells.IndexOf(cell));
        }
    }
}
