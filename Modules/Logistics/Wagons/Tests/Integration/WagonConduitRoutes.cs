using HarmonyLib;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Couriers with little energy, which follow the wires or stop beside them to charge.
public sealed partial class MachineTests
{
    private void WagonConduitRoutes()
    {
        Section("Detour", () => Within(4000, WagonFollowsTheWires));
        Section("Pause", () => Within(4000, WagonStopsToCharge));
        Section("Blackout", () => Within(4000, WagonWaitsForThePower));
        Section("New goal", () => Within(5000, WagonTakesANewGoalWhileItCharges));
        Section("Old trip", () => Within(3000, OldTripIsPaidBack));
    }

    // The wagons decide themselves how long they stand, but every run has to take the same number of ticks.
    private void Within(int ticks, Action run)
    {
        int end = Find.TickManager.TicksGame + ticks;
        run();
        AdvanceGrid(end - Find.TickManager.TicksGame);
    }

    private static T Of<T>(WagonTransit transit, string name) => (T)AccessTools.Field(typeof(WagonTransit), name).GetValue(transit);
    // What the trip has cost so far.
    private static float Driven(Wagon wagon) => wagon.ParentHolder is WagonTransit transit ? (float)(Of<double>(transit, "paid") / 30) : 0;
    private static float Waits(WagonTransit transit) => transit.Spawned ? Of<float>(transit, "waitingFor") : 0;

    // Runs until the wagon parks, and tells how far north it was and how long it stood.
    private (int north, int stood, float least) Arrive(Wagon wagon, WagonTransit transit, int ticks)
    {
        int north = 0, stood = 0;
        float least = float.MaxValue;
        for (int i = 0; i < ticks && !wagon.Spawned; i++)
        {
            AdvanceGrid(1);
            if (!transit.Spawned) break;
            north = Math.Max(north, transit.Position.z - At(0, 0).z);
            if (Waits(transit) > 0) stood++;
            least = Math.Min(least, Charge(wagon));
        }
        return (north, stood, least);
    }

    private void WagonFollowsTheWires()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -16, 16, 13);
        foreach (bool tired in new[] { false, true })
        {
            store.SetStoredEnergyPct(1);
            AdvanceGrid(10);
            var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: tired ? .6f : 5);
            var transit = Send(wagon, At(14, 0));
            if (transit == null) { Record(false, $"Detour: the wagon with {(tired ? "little" : "enough")} energy does not leave"); wagon.Destroy(); continue; }
            var (north, stood, least) = Arrive(wagon, transit, 3000);
            Record(wagon.Spawned && wagon.Position.x > At(8, 0).x && (tired ? north >= 6 : north < 5), $"Detour: with {(tired ? "little" : "enough")} energy it drives {north} cells to the north");
            Record(stood == 0 && least > 0, $"Detour: it does not stop ({stood} ticks, at least {least:F2})");
            wagon.Destroy();
        }
        store.parent.Destroy();
    }

    private void WagonStopsToCharge()
    {
        PrepareMap(unlimitedPower: false);
        // The wires end in the middle of the way.
        var store = Grid(1, -16, -8, 3);
        AdvanceGrid(10);
        var wagon = Park("RFE_WagonCourier", At(-16, 0), charge: .05f);
        wagon.GetComp<CompPowerTrader>().PowerOn = false;
        WagonTransit transit = null;
        AccessTools.Method(typeof(WagonFleet), "Order").Invoke(map.GetComponent<WagonFleet>(), [wagon, At(14, 0)]);
        for (int i = 0; i < 1200 && transit == null; i++)
        {
            AdvanceGrid(1);
            Thread.Sleep(2);
            transit = map.listerThings.AllThings.OfType<WagonTransit>().FirstOrDefault();
        }
        Record(transit != null, "Pause: a wagon beside a wire leaves");
        // It has charged a little before. Take that away, and it has to stop before the wires end.
        WagonSet(wagon, "Charge", .1f);
        int stop = 0;
        string text = null;
        for (int i = 0; i < 900 && stop == 0; i++)
        {
            AdvanceGrid(1);
            if (Waits(transit) > 0 && Of<double>(transit, "brakeSpeed") == 0) { stop = transit.Position.x - At(0, 0).x; text = transit.GetInspectString(); }
            else if (Waits(transit) == 0 && transit.Position.x < At(-9, 0).x) WagonSet(wagon, "Charge", .1f);
        }
        Record(stop is >= -10 and <= -1 && Of<bool>(transit, "Charging"), $"Pause: it stops where the wires still reach ({stop})");
        Record(text != null && !text.Contains("RFE_"), $"Pause: it says why ({text?.Replace("\n", " / ")})");
        var (_, stood, _) = Arrive(wagon, transit, 3000);
        Record(wagon.Spawned && wagon.Position.x > At(8, 0).x, $"Pause: then it drives to the end ({stood} ticks later, {Charge(wagon):F2} left)");
        wagon.Destroy();
        store.parent.Destroy();
    }

    private void WagonWaitsForThePower()
    {
        PrepareMap(unlimitedPower: false);
        var store = Grid(1, -16, -4, 3);
        AdvanceGrid(10);
        var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 5);
        var transit = Send(wagon, At(14, 0));
        store.SetStoredEnergyPct(0);
        WagonSet(wagon, "Charge", .1f);
        for (int i = 0; i < 900; i++) AdvanceGrid(1);
        var place = transit.Position;
        for (int i = 0; i < 300; i++) AdvanceGrid(1);
        Record(!wagon.Spawned && transit.Spawned && transit.Position == place && !TakesPower(transit) && place.x < At(4, 0).x,
            $"Blackout: without power it waits beside the wire ({place - At(0, 0)})");
        store.SetStoredEnergyPct(1);
        Arrive(wagon, transit, 3000);
        Record(wagon.Spawned && wagon.Position.x > At(8, 0).x, "Blackout: it goes on when the power is back");
        wagon.Destroy();
        store.parent.Destroy();
    }

    private void WagonTakesANewGoalWhileItCharges()
    {
        foreach (bool halt in new[] { false, true })
        {
            PrepareMap(unlimitedPower: false);
            var store = Grid(1, -16, -4, 3);
            AdvanceGrid(10);
            var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 5);
            var transit = Send(wagon, At(14, 0));
            store.SetStoredEnergyPct(0);
            WagonSet(wagon, "Charge", .3f);
            for (int i = 0; i < 900 && Waits(transit) == 0; i++) AdvanceGrid(1);
            bool waited = Waits(transit) > 0;
            AdvanceGrid(120);
            WagonSet(wagon, "Charge", .5f);
            if (halt) AccessTools.Method(typeof(WagonTransit), "StopTravel").Invoke(transit, null);
            else AccessTools.Method(typeof(WagonTransit), "ChangeDestination").Invoke(transit, [At(-8, -4)]);
            for (int i = 0; i < 1500 && !wagon.Spawned; i++) { AdvanceGrid(1); if (i < 300) Thread.Sleep(2); }
            Record(waited && Waits(transit) == 0 && (wagon.Spawned || halt && transit.StoppedInTransit), halt ? "New goal: a wagon that charges can be stopped" : $"New goal: a wagon that charges drives somewhere else ({wagon.Spawned})");
            if (transit.Spawned) transit.Destroy(); else wagon.Destroy();
            store.parent.Destroy();
        }
    }

    // Earlier versions took the energy for the whole trip at the start.
    private void OldTripIsPaidBack()
    {
        PrepareMap(unlimitedPower: false);
        var wagon = Park("RFE_WagonCourier", At(-14, 0), charge: 5);
        var transit = Send(wagon, At(14, 0));
        WagonSet(wagon, "Charge", 4f);
        foreach (var (name, value) in new (string, object)[] { ("paysWhileDriving", false), ("prepaid", 1f), ("prepaidCharge", 1f) })
            AccessTools.Field(typeof(WagonTransit), name).SetValue(transit, value);
        AdvanceGrid(1);
        float back = Charge(wagon) - 4;
        Record(back is > .3f and < 1, $"Old trip: the energy for the rest comes back ({back:F2} of 1)");
        Arrive(wagon, transit, 3000);
        Record(wagon.Spawned && Math.Abs(Charge(wagon) - 4) < .15f, $"Old trip: the whole trip costs the same ({Charge(wagon):F2} left of 4)");
        wagon.Destroy();
    }
}
