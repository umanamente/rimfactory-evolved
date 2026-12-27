using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// The Power link upgrade: a wagon charges from the grid of a linked storage, at any distance.
public sealed partial class MachineTests
{
    private void WagonPowerLink()
    {
        Section("Parked", WagonChargesFromStorage);
        Section("Order", WagonAsksStoragesInOrder);
        Section("Driving", WagonChargesFromStorageOnTheWay);
        Section("Save", WagonPowerChoiceSaved);
    }

    // A storage unit with its own wires and battery, far from the wagon.
    private (Building_ColdStorage Store, CompPowerBattery Battery) Depot(int x, int z, float charge = 1)
    {
        var battery = Grid(charge, x - 3, x + 3, z + 4);
        // The helper puts a wire below the storage unit. Without these it can stay on a net of its own.
        for (int i = 1; i < 4; i++) Place("PowerConduit", At(x, z + i));
        var store = Archive(At(x, z));
        AdvanceGrid(5);
        Record(store.GetComp<CompPowerTrader>().PowerNet == battery.PowerNet, "Setup: the storage unit is on the grid");
        return (store, battery);
    }

    private static void Install(Wagon wagon) => wagon.Installed.Add(ProjectRimFactory.Wagons.Module.PowerLink);

    // What the wagon took from this battery, without the use of the storage unit itself.
    private float Taken(CompPowerBattery battery, Building_ColdStorage store, Action run)
    {
        int start = Find.TickManager.TicksGame;
        float before = battery.StoredEnergy;
        run();
        float own = store.GetComp<CompPowerTrader>().PowerOutput * (Find.TickManager.TicksGame - start) / 60000;
        return before - battery.StoredEnergy + own;
    }

    private void WagonChargesFromStorage()
    {
        PrepareMap(unlimitedPower: false);
        var (store, battery) = Depot(-12, 4);
        var wagon = Park("RFE_WagonCourier", At(12, -6));
        var link = Connect(wagon, store);
        AdvanceGrid(300);
        Record(Charge(wagon) == 0, "Parked: a link without the upgrade gives no power");
        Install(wagon);
        float taken = Taken(battery, store, () => AdvanceGrid(600)), gained = Charge(wagon);
        Record(gained is > 1.75f and < 2.01f && wagon.PowerSource == store, $"Parked: the wagon charges at full power ({gained:F2})");
        Record(Math.Abs(taken - gained * 50) < 1.5f, $"Parked: the grid of the storage pays for it ({taken:F1} Wd for {gained * 50:F1})");
        link.Power = false;
        AdvanceGrid(60);
        gained = Charge(wagon);
        AdvanceGrid(300);
        Record(Charge(wagon) == gained && wagon.PowerSource == null, "Parked: a storage that gives only materials stops charging");
        link.Power = true;
        link.Enabled = false;
        AdvanceGrid(300);
        Record(Charge(wagon) > gained, "Parked: a storage can give only power");
        wagon.Destroy();
        Remove(store);
        battery.parent.Destroy();
    }

    private void WagonAsksStoragesInOrder()
    {
        PrepareMap(unlimitedPower: false);
        var (first, one) = Depot(-12, 4);
        var (second, two) = Depot(12, 4);
        var wagon = Park("RFE_WagonCourier", At(0, -14));
        Connect(wagon, first);
        Connect(wagon, second);
        Install(wagon);
        float a = 0, b = 0;
        void Run() => a = Taken(one, first, () => b = Taken(two, second, () => AdvanceGrid(300)));
        Run();
        Record(a > 8 && Math.Abs(b) < 1 && wagon.PowerSource == first, $"Order: the first storage pays ({a:F1} and {b:F1} Wd)");
        one.SetStoredEnergyPct(.1f);
        Run();
        Record(Math.Abs(a) < 1 && b > 8 && wagon.PowerSource == second, $"Order: the second one helps when the first runs low ({a:F1} and {b:F1} Wd)");
        // A wire beside the wagon comes before both.
        var near = Grid(1, 0, 6, -10);
        AdvanceGrid(240);
        float charge = Charge(wagon);
        Run();
        Record(Math.Abs(b) < 1 && Charge(wagon) > charge && wagon.PowerSource == null, $"Order: a wire nearby comes first ({b:F1} Wd from the storage)");
        wagon.Destroy();
        foreach (var store in new[] { first, second }) Remove(store);
        foreach (var battery in new[] { one, two, near }) battery.parent.Destroy();
    }

    private void WagonChargesFromStorageOnTheWay()
    {
        PrepareMap(unlimitedPower: false);
        var (store, battery) = Depot(0, 12);
        var wagon = Park("RFE_WagonCourier", At(-14, -8), charge: 10);
        Connect(wagon, store);
        Install(wagon);
        var transit = Send(wagon, At(14, -8));
        float before = Charge(wagon) + Driven(wagon), taken = Taken(battery, store, () => AdvanceGrid(300)), gained = Charge(wagon) + Driven(wagon) - before;
        Record(transit != null && !wagon.Spawned && gained > .15f && !TakesPower(transit), $"Driving: the wagon charges without a wire ({gained:F2})");
        Record(Math.Abs(taken - gained * 50) < 1.5f, $"Driving: the grid of the storage pays for it ({taken:F1} Wd for {gained * 50:F1})");
        for (int i = 0; i < 1300; i++) Advance(1);
        Record(wagon.Spawned, "Driving: the wagon arrives");
        wagon.Destroy();
        Remove(store);
        battery.parent.Destroy();
    }

    private void WagonPowerChoiceSaved()
    {
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "link.xml");
        foreach (bool old in new[] { false, true })
        {
            var link = new SupplyLink { Power = false };
            Scribe.saver.InitSaving(file, "links");
            try { Scribe_Deep.Look(ref link, "link"); }
            finally { Scribe.saver.FinalizeSaving(); }
            if (old) File.WriteAllText(file, File.ReadAllText(file).Replace("<power>False</power>", ""));
            SupplyLink loaded = null;
            Scribe.loader.InitLoading(file);
            try { Scribe_Deep.Look(ref loaded, "link"); }
            finally { Scribe.loader.FinalizeLoading(); }
            File.Delete(file);
            Record(loaded.Power == old, old ? "Save: a link from an older save gives power" : "Save: the choice stays");
        }
    }
}
