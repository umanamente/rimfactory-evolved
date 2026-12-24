using System.Diagnostics;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static StorageClearing Clearing(Building storage) => ((IClearableStorage)storage).Clearing;

    partial void AnswerClearing(Building storage, string answer) => Clearing(storage).Choose(Enum.Parse<ClearingMode>(answer));

    private static T Reload<T>(T thing, string label, params object[] args) where T : IExposable
    {
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "clearing.xml");
        Scribe.saver.InitSaving(file, "clearing");
        try { Scribe_Deep.Look(ref thing, label, args); }
        finally { Scribe.saver.FinalizeSaving(); }
        T loaded = default;
        Scribe.loader.InitLoading(file);
        try { Scribe_Deep.Look(ref loaded, label, args); }
        finally { Scribe.loader.FinalizeLoading(); }
        File.Delete(file);
        return loaded;
    }

    partial void ClearingState()
    {
        foreach (var mode in Enum.GetValues<ClearingMode>())
        {
            PrepareMap();
            var storage = Storage(ArchiveName, At(0, 0), 400);
            Order(storage, DesignationDefOf.Deconstruct);
            Advance(1);
            Clearing(storage).Choose(mode);
            Advance(4);
            var before = Signatures(Inside(storage));
            int total = Clearing(storage).Total;
            var saved = Reload(storage, "building");
            Remove((Building_ColdStorage)storage);
            GenSpawn.Spawn(saved, At(0, 0), map, Rot4.North, WipeMode.Vanish, true);
            Order(saved, DesignationDefOf.Deconstruct);
            Record(Clearing(saved).Mode == mode && Clearing(saved).Total == total && Clearing(saved).Holds &&
                Signatures(Inside(saved)).SequenceEqual(before), $"Save, {mode}: the answer and the contents are back");
            Advance(2);
            Record(Clearing(saved).Mode == mode && Inside(saved).Count < before.Length == (mode != ClearingMode.Wait),
                $"Save, {mode}: the work goes on ({Inside(saved).Count} of {before.Length} left)");
            Remove((Building_ColdStorage)saved);
        }

        PrepareMap();
        var gone = Storage(ArchiveName, At(0, 0), 200);
        var stacks = Signatures(Inside(gone));
        gone.Destroy();
        var pile = StorageClearings.On(map).Piles.Single();
        var copy = Reload(pile, "pile", map);
        Record(copy.Source == pile.Source && copy.Items.Count == 200 && Signatures(copy.Items).SequenceEqual(stacks) &&
            copy.Items.All(t => t.holdingOwner == copy.Items), "Save, removed storage: what still has to come out is saved with the map");
        Advance(60);
        Record(StorageClearings.On(map).Piles.Count == 0, "Removed storage: the map forgets it when everything is out");

        // The setting of older versions still means that the contents survive without a question.
        PrepareMap();
        var extension = ThingDef.Named(ArchiveName).GetModExtension<ProjectRimFactory.Storage.Editables.DefModExtension_Crate>();
        extension.destroyContainsItems = false;
        try
        {
            var storage = Storage(ArchiveName, At(0, 0), 40);
            Order(storage, DesignationDefOf.Deconstruct);
            Advance(30);
            Record(!storage.Destroyed && Inside(storage).Count == 0, "Setting: with it every order starts to unload at once");
        }
        finally { extension.destroyContainsItems = true; }

        PrepareMap();
        var twice = Storage(ArchiveName, At(0, 0), 100);
        Order(twice, DesignationDefOf.Deconstruct);
        Advance(1);
        Clearing(twice).Choose(ClearingMode.Unload);
        Advance(5);
        Clearing(twice).CancelOrder();
        Record(!Clearing(twice).Ordered && Clearing(twice).Mode == ClearingMode.Wait &&
            map.designationManager.AllDesignationsOn(twice).Count == 0, "Card: it can take the order back");
        Remove((Building_ColdStorage)twice);
    }

    partial void ClearingTiming()
    {
        PrepareMap(radius: 50);
        var clearings = StorageClearings.On(map);
        int worst = 0;
        double Longest(int ticks, out double mean)
        {
            double most = 0, sum = 0;
            worst = 0;
            for (int i = 0; i < ticks; i++)
            {
                // The first call is the one that begins the search.
                var watch = Stopwatch.StartNew();
                clearings.Tick();
                double ms = watch.Elapsed.TotalMilliseconds;
                if (ms > most) (most, worst) = (ms, i);
                sum += ms;
                Advance(1);
            }
            mean = sum / ticks;
            return most;
        }
        void Limit(string what, int ticks, double limit)
        {
            double most = Longest(ticks, out double mean);
            Record(most < limit, $"Timing, {what}: {mean:0.0000} ms on average, {most:0.000} ms at most (tick {worst})");
        }

        // A large base: the search first looks at every building.
        for (int i = 0; i < 1500; i++) Place(i % 5 == 0 ? "PRF_IOPort_I" : "PRF_Conveyor_Simple_I", At(-45 + i % 50, -45 + i / 50));
        foreach (string label in new[] { "first", "second", "third" })
        {
            var watch = Stopwatch.StartNew();
            var cells = new ClearingCells(map, CellRect.CenteredOn(At(0, 20), 1));
            double start = watch.Elapsed.TotalMilliseconds;
            cells.Advance(StorageClearings.CellsPerTick);
            Report($"Timing, {label} search among {map.listerBuildings.allBuildingsColonist.Count} buildings: start {start:0.00} ms, then {watch.Elapsed.TotalMilliseconds - start:0.00} ms");
        }
        PrepareMap(radius: 50);

        var storage = Storage(ArchiveName, At(0, 0), 10000);
        Limit("a storage without an order", 1000, 5);
        Order(storage, DesignationDefOf.Deconstruct);
        Limit("a storage that waits", 1000, 5);
        Clearing(storage).Choose(ClearingMode.Unload);
        Limit("unload 10,000 stacks", 1200, 5);
        Report($"left {Inside(storage).Count}");
        Clearing(storage).Choose(ClearingMode.Destroy);
        Limit("destroy the rest", 200, 5);
        Remove((Building_ColdStorage)storage);

        PrepareMap(radius: 50);
        storage = Storage(ArchiveName, At(0, 0), 10000);
        Order(storage, DesignationDefOf.Deconstruct);
        Clearing(storage).Choose(ClearingMode.Destroy);
        Limit("destroy 10,000 stacks", 150, 5);
        Remove((Building_ColdStorage)storage);

        // The second round has no more code to compile.
        foreach (string unit in new[] { ArchiveName, DigitalName, ArchiveName, DigitalName })
        {
            PrepareMap(radius: 50);
            storage = Storage(unit, At(0, 0), unit == ArchiveName ? 10000 : 700);
            var watch = Stopwatch.StartNew();
            storage.Destroy();
            double ms = watch.Elapsed.TotalMilliseconds;
            Report($"Timing, remove {unit} at once: {ms:0.00} ms");
            Limit($"after the removal of {unit}", 1200, 5);
        }
        PrepareMap(radius: 50);
    }
}
