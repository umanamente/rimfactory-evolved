using HarmonyLib;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// The battery of couriers and caravans, with real wires and real batteries.
public sealed partial class MachineTests
{
    private void WagonBattery()
    {
        Section("Charging", WagonCharges);
        Section("Reach", WagonReachesFurther);
        Section("Shortage", WagonLeavesPowerForTheColony);
        Section("Trip", WagonDrivesOnBattery);
        Section("Halt", WagonPaysOnlyForTheWay);
        Section("Supply", WagonOrdersOnBattery);
        Section("Chemfuel", ChargeIsNoChemfuel);
        Section("Save", WagonChargeSaved);
    }

    private static float Charge(Wagon wagon) => (float)AccessTools.Field(typeof(Wagon), "Charge").GetValue(wagon);

    // The usual helper of these tests puts a wire below every building with a plug.
    private Wagon Park(string name, IntVec3 cell, float charge = 0, float fuel = 0)
    {
        var wagon = (Wagon)ThingMaker.MakeThing(ThingDef.Named(name));
        wagon.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(wagon, cell, map, Rot4.North);
        WagonSet(wagon, "LastPark", Find.TickManager.TicksGame - 500);
        WagonSet(wagon, "Enabled", false);
        WagonSet(wagon, "Charge", charge);
        if (fuel > 0) wagon.GetComp<CompRefuelable>().Refuel(fuel);
        return wagon;
    }

    // The game connects wires once per frame, and these ticks have no frames.
    private void AdvanceGrid(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            map.powerNetManager.UpdatePowerNetsAndConnections_First();
            Advance(1);
        }
    }

    private CompPowerBattery Grid(float percent, int x0, int x1, int z)
    {
        for (int x = x0; x <= x1; x++) Place("PowerConduit", At(x, z));
        var battery = (Building)Place("Battery", At(x0, z + 1));
        var store = battery.GetComp<CompPowerBattery>();
        store.SetStoredEnergyPct(percent);
        return store;
    }

    private void WagonCharges()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -10, 0, 0);
        float before = store.StoredEnergy;
        var near = Park("RFE_WagonCourier", At(0, -4));
        var caravan = Park("RFE_WagonCaravan", At(-6, -4));
        var far = Park("RFE_WagonCourier", At(0, -10));
        var platform = Park("RFE_WagonPlatform", At(4, -3));
        AdvanceGrid(1500);
        float gained = Charge(near) + Charge(caravan), used = before - store.StoredEnergy;
        Record(Charge(near) is > 4 and < 5.01f && Charge(caravan) is > 4 and < 5.01f, $"Charging: both wagons near a wire charge ({Charge(near):F2} and {Charge(caravan):F2})");
        // A wagon counts what it has drawn once per second, so each of the two can be 10 Wd behind.
        Record(used - gained * 50 is > -4 and < 24, $"Charging: the colony pays for it ({used:F1} Wd for {gained * 50:F1})");
        Record(Charge(far) == 0, "Charging: a wagon eight cells away does not charge");
        Record(platform.GetComp<CompPowerTrader>() == null, "Charging: the simple wagon has no plug");
        // Two wagons have almost emptied the battery of the colony.
        store.SetStoredEnergyPct(1);
        WagonSet(near, "Charge", 20f);
        AdvanceGrid(120);
        Record(Charge(near) == 20 && near.GetComp<CompPowerTrader>().PowerOutput == 0, "Charging: a full wagon takes nothing");
        near.Installed.Add(ProjectRimFactory.Wagons.Module.Battery);
        AdvanceGrid(120);
        Record(Charge(near) > 20, $"Charging: a battery upgrade holds more ({Charge(near):F2})");
        near.Installed.Clear();
        WagonSet(near, "Charge", 1f);
        AdvanceGrid(120);
        string label = near.GetInspectString();
        Record(label.Contains("RFE_WagonBatteryCharging".Translate((Charge(near) / 20).ToStringPercent("F0"))), "Charging: the wagon tells that it charges");
        foreach (var cell in CellRect.FromLimits(At(-10, 0), At(0, 0)))
            foreach (var wire in cell.GetThingList(map).Where(t => t.def.defName == "PowerConduit").ToArray()) wire.Destroy();
        AdvanceGrid(120);
        float stopped = Charge(near);
        AdvanceGrid(300);
        Record(Charge(near) == stopped, "Charging: it stops when the wire is gone");
        foreach (var wagon in new[] { near, caravan, far, platform }) wagon.Destroy();
        store.parent.Destroy();
    }

    // Every battery upgrade adds two cells. The game itself connects nothing that far away.
    private void WagonReachesFurther()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -10, 10, 0);
        var first = Park("RFE_WagonCourier", At(-6, -9));
        var better = Park("RFE_WagonCourier", At(0, -9));
        for (int i = 0; i < 2; i++) better.Installed.Add(ProjectRimFactory.Wagons.Module.Battery);
        float before = store.StoredEnergy;
        AdvanceGrid(600);
        float gained = Charge(better), used = before - store.StoredEnergy;
        Record(Charge(first) == 0 && better.GetComp<CompPowerTrader>().connectParent == null && gained is > 1.75f and < 2.01f,
            $"Reach: only the better battery charges from there ({Charge(first):F2} and {gained:F2})");
        Record(used - gained * 50 is > -1 and < 4, $"Reach: the colony pays for it ({used:F1} Wd for {gained * 50:F1})");
        better.Installed.Clear();
        AdvanceGrid(120);
        gained = Charge(better);
        AdvanceGrid(120);
        Record(Charge(better) == gained && !better.Charging, "Reach: without the upgrade it stops");
        first.Destroy();
        better.Destroy();
        store.parent.Destroy();
    }

    private void WagonLeavesPowerForTheColony()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(.15f, -10, 0, 0);
        var lamp = (Building)Place("StandingLamp", At(-4, 1));
        var wagon = Park("RFE_WagonCourier", At(0, -4));
        int dark = 0;
        for (int i = 0; i < 1200; i++)
        {
            AdvanceGrid(1);
            if (i > 300 && !lamp.GetComp<CompPowerTrader>().PowerOn) dark++;
        }
        Record(Charge(wagon) == 0 && store.StoredEnergy > 80, $"Shortage: the last power stays in the colony ({store.StoredEnergy:F0} Wd left)");
        Record(dark == 0, $"Shortage: the lamp stays on ({dark} dark ticks)");
        wagon.Destroy();
        lamp.Destroy();
        store.parent.Destroy();
    }

    // The route is found on another thread. The number of ticks stays the same for every run.
    private WagonTransit Drive(Wagon wagon, IntVec3 goal, int ticks, Func<WagonTransit, bool> stop, IntVec3 shorter = default)
    {
        AccessTools.Method(typeof(WagonFleet), "Order").Invoke(map.GetComponent<WagonFleet>(), [wagon, goal]);
        WagonTransit seen = null;
        int turn = -1;
        for (int i = 0; i < ticks; i++)
        {
            AdvanceGrid(1);
            if (seen == null)
            {
                Thread.Sleep(2);
                seen = map.listerThings.AllThings.OfType<WagonTransit>().FirstOrDefault();
            }
            if (stop != null && seen is { Spawned: true } && stop(seen))
            {
                AccessTools.Method(typeof(WagonTransit), "StopTravel").Invoke(seen, null);
                stop = null;
                turn = i + 120;
            }
            if (i == turn && seen.Spawned) AccessTools.Method(typeof(WagonTransit), "ChangeDestination").Invoke(seen, [shorter]);
        }
        return seen;
    }

    private void WagonDrivesOnBattery()
    {
        PrepareMap(unlimitedPower: false);
        var wagon = Park("RFE_WagonCourier", At(-10, 0), charge: 5, fuel: 5);
        var tank = wagon.GetComp<CompRefuelable>();
        float fuel = tank.Fuel;
        var start = wagon.Position;
        Drive(wagon, At(8, 0), 2400, null);
        float used = 5 - Charge(wagon);
        Record(wagon.Spawned && wagon.Position != start, $"Trip: the wagon arrives ({wagon.Position})");
        Record(used is > .4f and < 2 && tank.Fuel == fuel, $"Trip: the battery pays and the tank stays full ({used:F2} used)");
        WagonSet(wagon, "Charge", .3f);
        float before = tank.Fuel;
        Drive(wagon, At(-10, 0), 2400, null);
        float burnt = before - tank.Fuel;
        Record(Charge(wagon) == 0 && burnt is > .1f and < 2, $"Trip: chemfuel pays the rest ({burnt:F2} used)");
        wagon.Destroy();
    }

    // The energy goes in small parts, so a wagon that is stopped early has paid for nothing else.
    private void WagonPaysOnlyForTheWay()
    {
        PrepareMap(unlimitedPower: false);
        var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 5, fuel: 5);
        var tank = wagon.GetComp<CompRefuelable>();
        float fuel = tank.Fuel, last = 5, half = 0, largest = 0;
        int begun = 0;
        Drive(wagon, At(14, 0), 2400, transit =>
        {
            float now = Charge((Wagon)transit.GetDirectlyHeldThings()[0]);
            largest = Math.Max(largest, last - now);
            last = now;
            if (++begun == 300) half = 5 - now;
            return begun == 300;
        }, At(-2, 0));
        float used = 5 - Charge(wagon);
        Record(largest is > 0 and < .05f, $"Halt: the battery empties in small parts (at most {largest:F3} at once)");
        Record(wagon.Spawned && half > .05f && used > half && used < .9f, $"Halt: only the way is paid ({half:F2} at the stop, {used:F2} in all)");
        Record(tank.Fuel == fuel, "Halt: the tank stays full");
        wagon.Destroy();
    }

    private void WagonOrdersOnBattery()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 1, _ => Stack(ThingDefOf.Gold, 100));
        var wagon = Park("RFE_WagonCourier", At(0, 0), charge: 3);
        foreach (var cell in CellRect.CenteredOn(At(-10, 0), 3))
            foreach (var wire in cell.GetThingList(map).Where(t => t.def.defName == "PowerConduit").ToArray()) wire.Destroy();
        WagonSet(wagon, "Enabled", true);
        Connect(wagon, archive);
        Keep(wagon, ThingDefOf.Gold, 60);
        Power(archive, true);
        Advance(900);
        Record(Loaded(wagon, ThingDefOf.Gold) == 0 && Charge(wagon) == 3, "Supply: the last fifth of the battery is kept for driving");
        WagonSet(wagon, "Charge", 8f);
        Advance(900);
        int loaded = Loaded(wagon, ThingDefOf.Gold);
        Record(loaded == 60 && Math.Abs(Charge(wagon) - 7.5f) < .01f, $"Supply: deliveries run on the battery alone ({loaded} of 60, {Charge(wagon):F2} left)");
        wagon.Destroy();
        Remove(archive);
    }

    private void ChargeIsNoChemfuel()
    {
        PrepareMap();
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Chemfuel).ToArray()) thing.Destroy();
        var wagon = Park("RFE_WagonCourier", At(0, 0), charge: 20);
        wagon.Destroy(DestroyMode.Deconstruct);
        Record(OnMap(ThingDefOf.Chemfuel) == 0, "Chemfuel: a charged wagon leaves no chemfuel behind");
    }

    private void WagonChargeSaved()
    {
        PrepareMap();
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "charge.xml");
        foreach (bool old in new[] { false, true })
        {
            var wagon = Park("RFE_WagonCourier", At(0, 0), charge: 7, fuel: 4);
            float fuel = wagon.GetComp<CompRefuelable>().Fuel;
            Scribe.saver.InitSaving(file, "wagons");
            try { Scribe_Deep.Look(ref wagon, "wagon"); }
            finally { Scribe.saver.FinalizeSaving(); }
            wagon.Destroy();
            // A save from before the battery has no such line.
            if (old) File.WriteAllLines(file, File.ReadAllLines(file).Where(l => !l.Contains("<charge>")));
            Wagon loaded = null;
            Scribe.loader.InitLoading(file);
            try { Scribe_Deep.Look(ref loaded, "wagon"); }
            finally { Scribe.loader.FinalizeLoading(); }
            Record(loaded != null && Charge(loaded) == (old ? 0 : 7) && loaded.GetComp<CompRefuelable>().Fuel == fuel,
                old ? "Save: an older wagon keeps its fuel and starts with an empty battery" : "Save: the charge is kept");
            File.Delete(file);
        }
    }
}
