using System.Diagnostics;
using System.Reflection;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Stored items must live exactly as in any container of the game. The archive only visits fewer of them.
public sealed partial class MachineTests
{
    private const float WarmRoom = 21f;

    // Writes down every call that the game makes to a stored item.
    public class TickProbe : ThingWithComps
    {
        internal readonly List<(int Tick, string Call, int Delta)> Calls = [];
        private void Log(string call, int delta = 0) => Calls.Add((Find.TickManager.TicksGame, call, delta));
        protected override void Tick() { base.Tick(); Log("tick"); }
        protected override void TickInterval(int delta) { base.TickInterval(delta); Log("interval", delta); }
        public override void TickRare() { base.TickRare(); Log("rare"); }
        public override void TickLong() { base.TickLong(); Log("long"); }
    }

    public class TickProbeHolder : TickProbe, IThingHolder
    {
        internal readonly ThingOwner<Thing> Inside;
        public TickProbeHolder() => Inside = new ThingOwner<Thing>(this);
        public ThingOwner GetDirectlyHeldThings() => Inside;
        public void GetChildHolders(List<IThingHolder> outChildren) { }
    }

    private static T Probe<T>(TickerType type, int id = 0) where T : TickProbe, new()
    {
        var def = new ThingDef
        {
            defName = "RFE_Test_" + typeof(T).Name + type, label = "probe", thingClass = typeof(T),
            category = ThingCategory.Item, tickerType = type, stackLimit = 1, useHitPoints = false
        };
        var probe = new T { def = def, stackCount = 1 };
        probe.PostMake();
        if (id != 0) probe.thingIDNumber = id;
        return probe;
    }

    private void ArchiveContents()
    {
        Section("Tick calls", SameTickCalls);
        Section("Rot", ArchiveRot);
        Section("Eggs", ArchiveEggs);
        Section("Nested", ArchiveNested);
        Section("Choice", ArchivePortChoice);
        Section("Packed", DigitalPackedBuildings);
        Section("Random", ArchiveRandomChanges);
    }

    // Two probes with one number: one in the archive, the other in a plain container.
    private void SameTickCalls()
    {
        PrepareMap();
        foreach (bool power in new[] { true, false })
        {
            var archive = Archive(At(0, 0), power);
            var plain = Probe<TickProbeHolder>(TickerType.Never);
            var pairs = new List<(TickProbe Stored, TickProbe Plain, string Name)>();
            foreach (var type in new[] { TickerType.Never, TickerType.Normal, TickerType.Rare, TickerType.Long })
                for (int i = 0; i < 6; i++)
                {
                    bool holds = i % 2 == 1;
                    TickProbe Make(int id) => holds ? Probe<TickProbeHolder>(type, id) : Probe<TickProbe>(type, id);
                    var stored = Make(0);
                    var copy = Make(stored.thingIDNumber);
                    pairs.Add((stored, copy, type + (holds ? " holder" : "")));
                    if (stored is TickProbeHolder outer)
                    {
                        var inner = Probe<TickProbe>(i == 1 ? TickerType.Normal : TickerType.Rare);
                        var innerCopy = Probe<TickProbe>(inner.def.tickerType, inner.thingIDNumber);
                        outer.Inside.TryAdd(inner, false);
                        ((TickProbeHolder)copy).Inside.TryAdd(innerCopy, false);
                        pairs.Add((inner, innerCopy, "inside " + type));
                    }
                    archive.GetDirectlyHeldThings().TryAdd(stored, false);
                    plain.Inside.TryAdd(copy, false);
                }
            for (int i = 0; i < 4100; i++) { Advance(1); plain.DoTick(); }
            foreach (var group in pairs.GroupBy(p => p.Name))
            {
                int calls = group.Sum(p => p.Plain.Calls.Count);
                bool same = group.All(p => p.Stored.Calls.SequenceEqual(p.Plain.Calls));
                Record(same && (calls > 0 || group.Key.StartsWith("Never")),
                    $"Tick calls, power {power}: {group.Key} as in a plain container ({calls} calls)");
            }
            archive.GetDirectlyHeldThings().Clear();
            Remove(archive);
        }
    }

    private void BuildWarmRoom()
    {
        PrepareMap();
        var rect = CellRect.CenteredOn(map.Center, 9);
        foreach (var cell in rect.EdgeCells)
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Steel), cell, map);
        foreach (var cell in rect) map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        map.regionAndRoomUpdater.TryRebuildDirtyRegionsAndRooms();
    }

    // Counts how often each item is due, so that the expected progress is exact.
    private Dictionary<Thing, int> AdvanceWarm(int ticks, IEnumerable<Thing> watched)
    {
        var due = watched.ToDictionary(t => t, _ => 0);
        for (int i = 0; i < ticks; i++)
        {
            At(2, 2).GetRoom(map).Temperature = WarmRoom;
            Advance(1);
            foreach (var item in due.Keys.ToArray())
                if (item.IsHashIntervalTick(250)) due[item]++;
        }
        return due;
    }

    private static float Rot(Thing item) => item.TryGetComp<CompRottable>().RotProgress;

    private void ArchiveRot()
    {
        BuildWarmRoom();
        var berries = ThingDef.Named("RawBerries");
        var archive = Archive(At(0, 0), false);
        Fill(archive, 12, _ => Stack(berries, 5));
        var floor = Enumerable.Range(0, 12).Select(i => GenSpawn.Spawn(Stack(berries, 5), At(i % 6 - 3, 5 + i / 6), map)).ToArray();
        CheckRot("Rot");

        var things = new List<Thing> { archive };
        var cell = archive.Position;
        // The ship switch keeps the contents inside while the building is off the map.
        var hook = MoveShipHook(true);
        try { archive.DeSpawn(DestroyMode.WillReplace); }
        finally { hook(); }
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "contents.xml");
        Scribe.saver.InitSaving(file, "contents");
        try { Scribe_Collections.Look(ref things, "things", LookMode.Deep); }
        finally { Scribe.saver.FinalizeSaving(); }
        bool format = !File.ReadAllText(file).Contains("dontTickContents");
        List<Thing> loaded = null;
        Scribe.loader.InitLoading(file);
        try { Scribe_Collections.Look(ref loaded, "things", LookMode.Deep); }
        finally { Scribe.loader.FinalizeLoading(); }
        File.Delete(file);
        Record(format, "Rot: the save has no new entry for the contents");
        archive = (Building_ColdStorage)GenSpawn.Spawn(loaded[0], cell, map);
        Record(archive.StoredItemsCount == 12, $"Rot: a loaded archive has all its food ({archive.StoredItemsCount} of 12)");
        CheckRot("Rot after loading");

        var last = archive.StoredItems[3];
        last.TryGetComp<CompRottable>().RotProgress = last.TryGetComp<CompRottable>().PropsRot.TicksToRotStart - 100;
        AdvanceWarm(260, []);
        Record(last.Destroyed && archive.StoredItemsCount == 11 && !archive.StoredItems.Contains(last),
            $"Rot: rotten food disappears from the archive ({archive.StoredItemsCount} of 11 left)");
        Remove(archive);

        void CheckRot(string label)
        {
            var stored = archive.StoredItems.ToArray();
            var before = stored.Concat(floor).ToDictionary(t => t, Rot);
            var due = AdvanceWarm(2600, stored);
            bool exact = stored.All(t => Math.Abs(Rot(t) - before[t] - 250 * due[t]) < 1);
            float here = stored.Average(t => Rot(t) - before[t]), there = floor.Average(t => Rot(t) - before[t]);
            Record(exact, $"{label}: every stack in the archive got each of its rare ticks");
            Record(here > 2400 && Math.Abs(here - there) <= 250, $"{label}: food spoils as fast as on the floor ({here:F0} and {there:F0})");
        }
    }

    private static Action MoveShipHook(bool value)
    {
        var field = typeof(ProjectRimFactory.Common.ProjectRimFactory_ModComponent)
            .GetField("ModSupport_SOS2_MoveShipFlagGetter", BindingFlags.Static | BindingFlags.NonPublic);
        var old = field.GetValue(null);
        field.SetValue(null, value ? typeof(MachineTests).GetMethod(nameof(ShipMoves), BindingFlags.Static | BindingFlags.NonPublic) : null);
        return () => field.SetValue(null, old);
    }

    private static readonly FieldInfo Gestation = typeof(CompHatcher).GetField("gestateProgress", BindingFlags.Instance | BindingFlags.NonPublic);
    private static float Hatch(Thing egg) => (float)Gestation.GetValue(egg.TryGetComp<CompHatcher>());

    private void ArchiveEggs()
    {
        BuildWarmRoom();
        var def = ThingDef.Named("EggChickenFertilized");
        var archive = Archive(At(0, 0));
        Fill(archive, 3, _ => Stack(def, 1));
        var floor = GenSpawn.Spawn(Stack(def, 1), At(4, 4), map);
        AdvanceWarm(1000, []);
        var eggs = archive.StoredItems.ToArray();
        Record(Hatch(floor) > 0 && eggs.All(e => Math.Abs(Hatch(e) - Hatch(floor)) < 1e-5f),
            $"Eggs: they grow as fast as on the floor ({Hatch(eggs[0]):F5} and {Hatch(floor):F5})");
        int before = Chicks();
        Gestation.SetValue(eggs[1].TryGetComp<CompHatcher>(), .99999f);
        AdvanceWarm(20, []);
        Record(eggs[1].Destroyed && archive.StoredItemsCount == 2 && Chicks() == before + 1,
            $"Eggs: a chick hatches from the archive ({Chicks() - before}), {archive.StoredItemsCount} eggs left");
        float grown = Hatch(eggs[2]);
        AdvanceWarm(10, []);
        Record(Hatch(eggs[2]) > grown && Hatch(eggs[0]) > grown - 1e-4f, "Eggs: the others keep growing");
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
        Remove(archive);

        int Chicks() => map.mapPawns.AllPawnsSpawned.Count(p => p.def.defName == "Chicken");
    }

    private void ArchiveNested()
    {
        BuildWarmRoom();
        var archive = Archive(At(0, 0));
        var berries = ThingDef.Named("RawBerries");
        var inner = (Building_ColdStorage)ThingMaker.MakeThing(ThingDef.Named(ArchiveName));
        inner.GetDirectlyHeldThings().TryAdd(Stack(berries, 5), false);
        var food = inner.StoredItems[0];
        var hare = PawnGenerator.GeneratePawn(PawnKindDef.Named("Hare"));
        GenSpawn.Spawn(hare, At(5, 5), map);
        hare.Kill(null);
        var corpse = hare.Corpse;
        corpse.DeSpawn();
        archive.GetDirectlyHeldThings().TryAdd(corpse, false);
        archive.GetDirectlyHeldThings().TryAdd(inner.MakeMinified(), false);
        float corpseBefore = Rot(corpse);
        var due = AdvanceWarm(1500, [food, corpse]);
        // The game itself visits the contents of a packed container twice.
        Record(Math.Abs(Rot(food) - 500 * due[food]) < 1 && due[food] >= 6, $"Nested: food in a packed archive spoils ({Rot(food):F0})");
        Record(Math.Abs(Rot(corpse) - corpseBefore - 250 * due[corpse]) < 1, $"Nested: a corpse decays ({Rot(corpse) - corpseBefore:F0})");
        Remove(archive);
    }

    private void ArchivePortChoice()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var owner = archive.GetDirectlyHeldThings();
        foreach (var (def, count) in new[] { (ThingDefOf.Steel, 40), (ThingDefOf.Gold, 11), (ThingDefOf.Silver, 9), (ThingDefOf.Gold, 13) })
            owner.TryAdd(Stack(def, count), false);
        var first = archive.StoredItems[1];
        var port = Port(At(6, 0), archive, StorageIOMode.Output);
        Power(port, true);
        Advance(20);
        var shown = port.Position.GetFirstItem(map);
        Record(shown == first && shown.stackCount == 24, $"Choice: gold comes from the first gold stack, then the next one ({shown?.stackCount})");
        shown?.Destroy();
        port.GetStoreSettings().filter.SetAllow(ThingDefOf.Silver, true);
        owner.TryAdd(Stack(ThingDefOf.Gold, 5), false);
        Advance(20);
        shown = port.Position.GetFirstItem(map);
        Record(shown?.def == ThingDefOf.Silver, $"Choice: with several allowed kinds the oldest stack comes first ({shown?.def})");
        port.GetStoreSettings().filter.SetDisallowAll();
        shown?.Destroy();
        var stool = ThingMaker.MakeThing(ThingDef.Named("Stool"), ThingDefOf.Steel);
        port.GetStoreSettings().filter.SetAllow(stool.def, true);
        var packed = stool.MakeMinified();
        owner.TryAdd(packed, false);
        Advance(20);
        Record(packed.Spawned && packed.Position == port.Position, "Choice: a port gives out a packed building");
        if (packed.Spawned) packed.Destroy();
        port.Destroy();
        Remove(archive);
    }

    // The filter names the building inside the package.
    private void DigitalPackedBuildings()
    {
        PrepareMap();
        var digital = (Building_MassStorageUnit)Place(DigitalName, At(0, 0));
        digital.PostMapInit();
        Power(digital, true);
        var port = (Building_StorageUnitIOBase)Place("PRF_IOPort_I", At(8, 0));
        port.IOMode = StorageIOMode.Output;
        port.BoundStorageUnit = digital;
        Power(port, true);
        var filter = port.GetStoreSettings().filter;
        filter.SetDisallowAll();

        var chair = Packed("DiningChair");
        Advance(20);
        Record(!OnPort(chair) && digital.StoredItems.Contains(chair), "Packed: with an empty filter the building stays in the digital storage unit");
        foreach (string name in new[] { "Stool", "WallLamp" })
        {
            var wanted = Packed(name);
            filter.SetAllow(ThingDef.Named(name), true);
            Advance(20);
            Record(OnPort(wanted), $"Packed: a port gives out the allowed {name}");
            Record(digital.StoredItems.Contains(chair), $"Packed: the other building stays while {name} is allowed");
            wanted.Destroy();
            filter.SetDisallowAll();
        }

        var good = Packed("DiningChair");
        Quality(chair, QualityCategory.Poor);
        Quality(good, QualityCategory.Excellent);
        filter.SetAllow(ThingDef.Named("DiningChair"), true);
        filter.AllowedQualityLevels = new QualityRange(QualityCategory.Good, QualityCategory.Legendary);
        Advance(20);
        Record(OnPort(good) && digital.StoredItems.Contains(chair), "Packed: the quality range looks at the building inside");
        good.Destroy();
        chair.Destroy();
        port.Destroy();
        digital.Destroy();

        Thing Packed(string name)
        {
            var def = ThingDef.Named(name);
            var packed = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null).MakeMinified();
            digital.HandleNewItem(packed);
            return packed;
        }

        bool OnPort(Thing item) => item.Spawned && item.Position == port.Position;

        static void Quality(Thing packed, QualityCategory quality) =>
            packed.GetInnerIfMinified().TryGetComp<CompQuality>().SetQuality(quality, null);
    }

    private void ArchiveRandomChanges()
    {
        BuildWarmRoom();
        var archive = Archive(At(0, 0));
        var owner = archive.GetDirectlyHeldThings();
        var random = new Random(12345);
        var defs = new[] { ThingDefOf.Steel, ThingDefOf.Gold, ThingDef.Named("RawBerries"), ThingDef.Named("EggChickenFertilized"), ThingDefOf.WoodLog };
        var expected = defs.ToDictionary(d => d, _ => 0);
        bool order = true, amounts = true, listed = true;
        for (int step = 0; step < 3000; step++)
        {
            var def = defs[random.Next(defs.Length)];
            int count = random.Next(1, def.stackLimit + 1);
            var item = archive.StoredItemsCount > 0 ? archive.StoredItems[random.Next(archive.StoredItemsCount)] : null;
            switch (random.Next(7))
            {
                case 0: case 1: archive.HandleNewItem(Stack(def, count)); expected[def] += count; break;
                case 2: owner.TryAdd(Stack(def, count), false); expected[def] += count; break;
                case 3: owner.TryAdd(Stack(def, count)); expected[def] += count; break;
                case 4 when item != null:
                    var part = owner.Take(item, random.Next(1, item.stackCount + 1));
                    expected[part.def] -= part.stackCount;
                    part.Destroy();
                    break;
                case 5 when item != null: expected[item.def] -= item.stackCount; item.Destroy(); break;
                case 6 when item != null: expected[item.def] -= item.stackCount; archive.HandleMoveItem(item); item.Destroy(); break;
            }
            if (step % 50 == 0) Advance(1);
            amounts &= defs.All(d => Held(archive, d) == expected[d]);
            listed &= Listed();
            order &= archive.StoredItems.All(t => !t.Destroyed && t.holdingOwner == owner);
        }
        Record(amounts, "Random: 3,000 changes lose and copy nothing");
        Record(order, "Random: the archive holds only living items");
        Record(listed, "Random: the index matches the container after every change");
        archive.StoredItems.RemoveAt(archive.StoredItemsCount - 1);
        Record(Listed(), "Random: the index notices a change that the container did not report");
        var food = archive.StoredItems.Where(t => t.def.defName == "RawBerries").ToDictionary(t => t, Rot);
        var eggs = archive.StoredItems.Where(t => t.TryGetComp<CompHatcher>() != null).ToDictionary(t => t, Hatch);
        var due = AdvanceWarm(1000, food.Keys);
        float growth = 1000 / (ThingDef.Named("EggChickenFertilized").GetCompProperties<CompProperties_Hatcher>().hatcherDaystoHatch * 60000f);
        Record(food.Count > 0 && food.All(f => Math.Abs(Rot(f.Key) - f.Value - 250 * due[f.Key]) < 1),
            $"Random: every stack of food left still gets its ticks ({food.Count})");
        Record(eggs.Count > 0 && eggs.All(e => Math.Abs(Hatch(e.Key) - e.Value - growth) < 1e-4f),
            $"Random: every egg left still grows ({eggs.Count})");
        Remove(archive);

        bool Listed()
        {
            var index = archive.OutputIndex();
            return index.Ordered.SequenceEqual(archive.StoredItems) && index.Definitions.All(d =>
                index.OfDef(d).SequenceEqual(archive.StoredItems.Where(t => t.def == d)));
        }
    }

    private void ArchiveTiming()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var ports = new List<Building_StorageUnitIOBase>();
        Advance(300);
        Time("empty");
        Fill(archive, ArchiveLimit, _ => Stack(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit));
        Time("steel");
        ports.Add(Port(At(6, 0), archive, StorageIOMode.Output));
        Power(ports[0], true);
        Time("steel, 1 idle port");
        for (int i = 1; i < 10; i++) { ports.Add(Port(At(6, i), archive, StorageIOMode.Output)); Power(ports[i], true); }
        Time("steel, 10 idle ports");
        Clear();
        var berries = ThingDef.Named("RawBerries");
        Fill(archive, ArchiveLimit, _ => Stack(berries, 1));
        Time("food");
        Clear();

        var kinds = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.category == ThingCategory.Item && !d.MadeFromStuff &&
                d.EverStorable(false) && d.tickerType != TickerType.Normal && d != ThingDefOf.Gold && !d.IsCorpse && !d.Minifiable &&
                (d.thingClass == typeof(ThingWithComps) || d.thingClass == typeof(Thing)))
            .OrderBy(d => d.defName, StringComparer.Ordinal).Take(100).ToArray();
        var egg = ThingDef.Named("EggChickenFertilized");
        // One stack out of twenty has to be visited every tick.
        Fill(archive, ArchiveLimit, i => Stack(i % 20 == 0 ? egg : kinds[i % kinds.Length], 1));
        Time($"mixed, 10 idle ports, {kinds.Length} kinds");
        foreach (var port in ports) port.Destroy();
        ports.Clear();
        Time("mixed");
        var counter = Stopwatch.StartNew();
        for (int i = 0; i < 200; i++) map.resourceCounter.UpdateResourceCounts();
        Report($"MEASURE|stock update, mixed|{counter.Elapsed.TotalMilliseconds / 200:F5}");
        var bench = (Building_WorkTable)Place("TableMachining", At(12, 10));
        var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed("Make_ComponentIndustrial"))
            { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1000 };
        bench.BillStack.AddBill(bill);
        counter.Restart();
        for (int i = 0; i < 200; i++) bill.recipe.WorkerCounter.CountProducts(bill);
        Report($"MEASURE|bill count, mixed|{counter.Elapsed.TotalMilliseconds / 200:F5}");
        bench.Destroy();
        Clear();

        Fill(archive, ArchiveLimit - 100, _ => Stack(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit));
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 50; i++) archive.HandleNewItem(Stack(ThingDefOf.Gold, 30));
        Report($"MEASURE|intake of short stacks|{watch.Elapsed.TotalMilliseconds / 50:F5}");
        int held = archive.StoredItemsCount;
        watch.Restart();
        map.resourceCounter.UpdateResourceCounts();
        watch.Restart();
        for (int i = 0; i < 200; i++) map.resourceCounter.UpdateResourceCounts();
        Report($"MEASURE|stock update, steel|{watch.Elapsed.TotalMilliseconds / 200:F5}");
        watch.Restart();
        int offers = TradeUtility.AllLaunchableThingsForTrade(map).Count();
        Report($"MEASURE|trade list|{watch.Elapsed.TotalMilliseconds:F3}");
        Record(held == ArchiveLimit - 100 + 1500 / ThingDefOf.Gold.stackLimit && offers >= held, $"Timing: the archive holds what was delivered ({held}, {offers} offers)");
        Remove(archive);

        void Clear() => archive.GetDirectlyHeldThings().ClearAndDestroyContents();
        // The rest of the map takes more time than the archive and changes from run to run.
        // So the second number covers only the archive and its ports.
        void Time(string name)
        {
            Advance(60);
            Report($"MEASURE|{name}|{Median(() => Advance(500)):F5}");
            Report($"MEASURE|{name}, alone|{Median(() =>
            {
                for (int i = 0; i < 500; i++)
                {
                    Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + 1);
                    archive.DoTick();
                    foreach (var port in ports) port.DoTick();
                }
            }):F5}");
        }

        static double Median(Action work)
        {
            GC.Collect();
            var samples = new double[5];
            for (int i = 0; i < samples.Length; i++)
            {
                var clock = Stopwatch.StartNew();
                work();
                samples[i] = clock.Elapsed.TotalMilliseconds / 500;
            }
            Array.Sort(samples);
            return samples[2];
        }
    }
}
