using HarmonyLib;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Couriers that charge from the wires beside their route.
public sealed partial class MachineTests
{
    private void WagonDriveCharging()
    {
        Section("Along a wire", WagonChargesOnTheWay);
        Section("Far wire", WagonDrivesPastAFarWire);
        Section("Cut wire", WagonPassesACutWire);
        Section("Shared", WagonsShareTheSurplus);
        Section("Save", WagonTripKeepsItsWires);
    }

    private static bool TakesPower(WagonTransit transit) => (bool)AccessTools.Field(typeof(WagonTransit), "Charging").GetValue(transit);

    private WagonTransit Send(Wagon wagon, IntVec3 goal)
    {
        AccessTools.Method(typeof(WagonFleet), "Order").Invoke(map.GetComponent<WagonFleet>(), [wagon, goal]);
        WagonTransit found = null;
        for (int i = 0; i < 300; i++)
        {
            AdvanceGrid(1);
            if (found != null) continue;
            Thread.Sleep(2);
            found = map.listerThings.AllThings.OfType<WagonTransit>().FirstOrDefault(t => t.GetDirectlyHeldThings().Contains(wagon));
        }
        return found;
    }

    private void WagonChargesOnTheWay()
    {
        PrepareMap(unlimitedPower: false);
        float[] left = new float[2], stored = new float[2];
        for (int run = 0; run < 2; run++)
        {
            // Without the wires, the same trip shows what it costs.
            var store = run == 0 ? null : Grid(1, -16, 16, 4);
            AdvanceGrid(10);
            var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 10);
            wagon.GetComp<CompPowerTrader>().PowerOn = false;
            stored[run] = store?.StoredEnergy ?? 0;
            var transit = Send(wagon, At(14, 0));
            for (int i = 0; i < 1500; i++) if (!wagon.Spawned) AdvanceGrid(1); else Advance(1);
            stored[run] -= store?.StoredEnergy ?? 0;
            left[run] = Charge(wagon);
            Record(transit != null && wagon.Spawned && wagon.Position.x > At(8, 0).x, "Along a wire: the wagon arrives");
            wagon.Destroy();
            store?.parent.Destroy();
        }
        float cost = 10 - left[0], gained = left[1] - left[0];
        Record(gained > cost * 3 && gained < 6, $"Along a wire: the wagon gains more than the trip costs ({gained:F2} of {cost:F2})");
        Record(Math.Abs(stored[1] - gained * 50) < 3, $"Along a wire: the colony pays for it ({stored[1]:F1} Wd for {gained * 50:F1})");
    }

    private void WagonDrivesPastAFarWire()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -16, 16, 10);
        foreach (int level in new[] { 0, 3 })
        {
            var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 10);
            for (int i = 0; i < level; i++) wagon.Installed.Add(ProjectRimFactory.Wagons.Module.Battery);
            var transit = Send(wagon, At(14, 0));
            Record(transit != null && TakesPower(transit) == level > 0, $"Far wire: battery {level} {(level > 0 ? "charges" : "does not charge")} ten cells away");
            for (int i = 0; i < 1500; i++) if (!wagon.Spawned) AdvanceGrid(1); else Advance(1);
            wagon.Destroy();
        }
        store.parent.Destroy();
    }

    private void WagonPassesACutWire()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -16, 16, 4);
        var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 10);
        var transit = Send(wagon, At(14, 0));
        bool before = TakesPower(transit);
        foreach (var wire in map.listerThings.AllThings.Where(t => t.def.defName == "PowerConduit").ToArray()) wire.Destroy();
        AdvanceGrid(61);
        float charge = Charge(wagon) + Driven(wagon);
        AdvanceGrid(200);
        Record(before && !TakesPower(transit) && Math.Abs(Charge(wagon) + Driven(wagon) - charge) < .001f, "Cut wire: charging stops");
        for (int i = 0; i < 1300; i++) Advance(1);
        Record(wagon.Spawned, "Cut wire: the wagon arrives anyway");
        wagon.Destroy();
        store.parent.Destroy();
    }

    // Two wagons beside one weak net must not get more than it makes.
    private void WagonsShareTheSurplus()
    {
        PrepareMap(unlimitedPower: false);
        for (int x = -16; x <= 16; x++) Place("PowerConduit", At(x, 0));
        var generator = (Building)ThingMaker.MakeThing(ThingDef.Named("WoodFiredGenerator"));
        generator.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(generator, At(-16, 1), map, Rot4.North);
        generator.GetComp<CompRefuelable>().Refuel(50);
        var wagons = new[] { Park("RFE_WagonCourier", At(-14, -4), charge: 10), Park("RFE_WagonCourier", At(-14, 5), charge: 10) };
        var fleet = map.GetComponent<WagonFleet>();
        for (int i = 0; i < 2; i++) AccessTools.Method(typeof(WagonFleet), "Order").Invoke(fleet, [wagons[i], At(14, i == 0 ? -4 : 5)]);
        for (int i = 0; i < 400; i++) { AdvanceGrid(1); if (wagons.Any(w => w.Spawned)) Thread.Sleep(2); }
        float start = wagons.Sum(w => Charge(w) + Driven(w));
        AdvanceGrid(300);
        float gained = wagons.Sum(w => Charge(w) + Driven(w)) - start, made = generator.GetComp<CompPowerTrader>().PowerOutput * 300 / 60000 / 50;
        Record(wagons.All(w => !w.Spawned) && made > 0 && Math.Abs(gained - made) < .01f, $"Shared: both get what the generator makes ({gained:F3} of {made:F3})");
        for (int i = 0; i < 1100; i++) Advance(1);
        foreach (var wagon in wagons) wagon.Destroy();
        generator.Destroy();
    }

    private void WagonTripKeepsItsWires()
    {
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "trip.xml");
        foreach (bool old in new[] { false, true })
        {
            PrepareMap(unlimitedPower: false);
            var store = Grid(1, -16, 16, 4);
            var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 10);
            var transit = Send(wagon, At(14, 0));
            var place = transit.Position;
            Scribe.saver.InitSaving(file, "trips");
            try { Scribe_Deep.Look(ref transit, "trip"); }
            finally { Scribe.saver.FinalizeSaving(); }
            transit.Destroy();
            if (old)
            {
                // A save from before this feature has no list of wires.
                var text = File.ReadAllText(file);
                int from = text.IndexOf("<driveWires>"), to = text.IndexOf("</driveWires>") + 13;
                File.WriteAllText(file, text.Remove(from, to - from));
            }
            WagonTransit loaded = null;
            Scribe.loader.InitLoading(file);
            try { Scribe_Deep.Look(ref loaded, "trip"); }
            finally { Scribe.loader.FinalizeLoading(); }
            File.Delete(file);
            GenSpawn.Spawn(loaded, place, map, Rot4.North, WipeMode.Vanish, respawningAfterLoad: true);
            wagon = (Wagon)loaded.GetDirectlyHeldThings()[0];
            float before = Charge(wagon) + Driven(wagon);
            AdvanceGrid(240);
            float after = Charge(wagon) + Driven(wagon);
            Record(old ? Math.Abs(after - before) < .001f : after > before + .1f, old ? "Save: a trip from an older save goes on without charging" : "Save: a loaded trip goes on charging");
            AdvanceGrid(1300);
            Record(wagon.Spawned, "Save: the loaded trip ends");
            wagon.Destroy();
            store.parent.Destroy();
        }
    }
}
