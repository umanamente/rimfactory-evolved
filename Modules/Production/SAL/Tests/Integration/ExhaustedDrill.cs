using System.Reflection;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // A deep drill in front of a S.A.L. miner must stay as easy to take away as one without it.
    private void ExhaustedDrill()
    {
        bool bedrock = map.Biome.hasBedrock;
        try
        {
            foreach (string order in new[] { "uninstall", "reinstall", "deconstruct" })
            {
                TakeDrill(order, "ore left", ore: 5000, rock: false);
                TakeDrill(order, "nothing left", ore: 1, rock: false);
                TakeDrill(order, "only rock left", ore: 1, rock: true);
            }
        }
        finally { map.Biome.hasBedrock = bedrock; }
    }

    private void TakeDrill(string order, string state, int ore, bool rock)
    {
        PrepareMap();
        map.Biome.hasBedrock = rock;
        foreach (var cell in CellRect.CenteredOn(map.Center, 20)) map.deepResourceGrid.SetAt(cell, null, 0);
        string name = $"{order}, {state}";

        var drill = (Building)Place("DeepDrill", At(0, 0));
        var miner = Place("PRF_SALAutoMinerI", drill.InteractionCell);
        // The same drill without a miner shows what the game itself does.
        var plain = (Building)Place("DeepDrill", At(10, 0));
        map.deepResourceGrid.SetAt(drill.Position, ThingDefOf.Steel, ore);
        var comp = drill.GetComp<CompDeepDrill>();
        typeof(CompDeepDrill).GetField("portionProgress", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(comp, 9900f);
        Advance(3000);
        int mined = map.listerThings.ThingsOfDef(ThingDefOf.Steel).Where(t => t.Position.InHorDistOf(drill.Position, 4)).Sum(t => t.stackCount);
        Record(mined > 0 && comp.ValuableResourcesPresent() == ore > 1 && comp.CanDrillNow() == (ore > 1 || rock) &&
            drill.IsForbidden(Faction.OfPlayer) == rock, $"{name}: the miner took the ore, steel={mined > 0}, forbidden={drill.IsForbidden(Faction.OfPlayer)}");
        Record(map.reservationManager.IsReserved(drill), $"{name}: the miner keeps the drill for itself");

        var pawn = Remover();
        var target = At(0, 8);
        foreach (var (building, place) in new[] { (drill, target), (plain, At(10, 8)) })
        {
            building.SetForbidden(false, false);
            if (order == "reinstall") GenConstruct.PlaceBlueprintForReinstall(building, place, map, Rot4.North, Faction.OfPlayer);
            else Order(building, order == "uninstall" ? DesignationDefOf.Uninstall : DesignationDefOf.Deconstruct);
        }
        Record(!map.reservationManager.IsReserved(drill), $"{name}: the order releases the drill");
        Advance(6000);
        bool Done(Building building, IntVec3 place) => order switch
        {
            "uninstall" => building.ParentHolder is MinifiedThing,
            "reinstall" => building.Spawned && building.Position == place,
            _ => building.Destroyed
        };
        Record(Done(plain, At(10, 8)), $"{name}: a colonist takes the drill without a miner");
        Record(Done(drill, target), $"{name}: a colonist takes the drill with a miner");
        Record(!miner.Destroyed, $"{name}: the miner is not lost");
        pawn.Destroy();
    }
}
