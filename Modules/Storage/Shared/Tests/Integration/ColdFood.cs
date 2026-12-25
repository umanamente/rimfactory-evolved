using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// The refrigerated storage unit and the fridge port cool their items without any other mod.
public sealed partial class MachineTests
{
    private void ColdFood()
    {
        var climate = map.Biome.constantOutdoorTemperature;
        map.Biome.constantOutdoorTemperature = 21;
        try
        {
            foreach (string name in new[] { "PRFCoolDSU", "PRF_IOPort_IFridge" }) Section(name, () => Refrigerated(name));
            Section("Plain storage", PlainStorage);
        }
        finally { map.Biome.constantOutdoorTemperature = climate; }
    }

    private void Refrigerated(string name)
    {
        PrepareMap();
        Check(DefDatabase<ThingDef>.GetNamedSilentFail(name) != null, $"{name} exists without a fridge mod");
        var building = (Building)Place(name, At(0, 0));
        var cold = Meal(building);
        var warm = Meal(null);

        Advance(5000);
        float cool = cold.AmbientTemperature;
        Record(cool is < 0 and > -30 && warm.AmbientTemperature > 15, $"{name}: item at {cool:F0}, room at {warm.AmbientTemperature:F0}");
        Rots(name + " with power", cold, warm, 5000, frozen: true);

        // Without power the cold lasts for a while, then the food is as warm as the room.
        DebugSettings.unlimitedPower = false;
        Power(building, false);
        Advance(1000);
        Record(cold.AmbientTemperature > cool && cold.AmbientTemperature < 0, $"{name}: still frozen at {cold.AmbientTemperature:F0} soon after the power is lost");
        Advance(25000);
        Record(Math.Abs(cold.AmbientTemperature - warm.AmbientTemperature) < 1, $"{name}: room temperature after a long outage, {cold.AmbientTemperature:F0}");
        Rots(name + " without power", cold, warm, 2500, frozen: false);

        DebugSettings.unlimitedPower = true;
        Power(building, true);
        Advance(5000);
        Rots(name + " with power again", cold, warm, 2500, frozen: true);

        var cooler = building.AllComps.OfType<CompTempControl>().Single();
        cooler.TargetTemperature = 5;
        Advance(8000);
        Record(Math.Abs(cold.AmbientTemperature - 5) < .5f, $"{name}: item follows the chosen temperature, {cold.AmbientTemperature:F1}");
        Record(Scribe.saver.DebugOutputFor(building).Contains("<coolerTarget>5</coolerTarget>"), $"{name}: the chosen temperature is saved");

        // A packed building keeps its settings and cools again at its new place.
        cold.DeSpawn();
        building.DeSpawn();
        GenSpawn.Spawn(building, At(6, 0), map);
        Place("PowerConduit", At(6, 0));
        Power(building, true);
        GenSpawn.Spawn(cold, building.Position, map);
        Advance(5000);
        Record(Math.Abs(cold.AmbientTemperature - 5) < .5f, $"{name}: cools again after a move, {cold.AmbientTemperature:F1}");
        cold.DeSpawn();
        GenSpawn.Spawn(cold, At(-6, 0), map);
        Record(cold.AmbientTemperature == warm.AmbientTemperature, $"{name}: an item outside is as warm as the room");

        string card = building.GetInspectString();
        Record(card.Contains($"{"Temperature".Translate()}: {5f.ToStringTemperature("F0")}") && !card.Contains("\n\n"), $"{name}: the card shows the temperature");
        building.GetGizmos().OfType<Command_Action>().Single(g => g.defaultLabel == "CommandResetTemp".Translate()).action();
        Record(cooler.TargetTemperature == -10, $"{name}: the reset button freezes again, {cooler.TargetTemperature:F0}");
    }

    private void PlainStorage()
    {
        foreach (string name in new[] { DigitalName, "PRF_IOPort_I" })
        {
            PrepareMap();
            var stored = Meal((Building)Place(name, At(0, 0)));
            Rots(name, stored, Meal(null), 2500, frozen: false);
        }
    }

    private Thing Meal(Building building)
    {
        var meal = Stack(ThingDefOf.MealSimple, 5);
        if (building is Building_MassStorageUnitPowered store)
        {
            store.PostMapInit();
            store.HandleNewItem(meal);
        }
        else GenSpawn.Spawn(meal, building?.Position ?? At(-8, 0), map);
        return meal;
    }

    private void Rots(string state, Thing stored, Thing outside, int ticks, bool frozen)
    {
        static float Age(Thing item) => item.TryGetComp<CompRottable>().RotProgress;
        float a = Age(stored), b = Age(outside);
        Advance(ticks);
        a = Age(stored) - a;
        b = Age(outside) - b;
        Record(stored.Spawned && b > 0 && (frozen ? a == 0 : Math.Abs(a - b) <= 300), $"{state}: aged {a:F0} ticks, on the floor {b:F0}");
    }
}