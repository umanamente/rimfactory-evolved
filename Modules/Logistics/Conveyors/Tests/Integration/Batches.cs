using System.Collections;
using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Enough for a Mk.II arm to pick up and deliver several times.
    private const int ArmCycles = 400;

    private void Batches()
    {
        PrepareMap();
        ArmJobs();
        ArmsAndBelts();
        CollectingBelts();
        SavedBatches();
    }

    private void ArmJobs()
    {
        var arm = Arm(At(-10, 10));
        IntVec3 input = arm.Position + IntVec3.West, output = arm.Position + IntVec3.East;
        Put(ThingDefOf.Steel, 75, input);
        Advance(120);
        Check(Lying(input) == 75 && arm.Rule == ArmRule.Default && arm.Untouched, "A new arm is off and moves everything");

        arm.Rule = arm.Rule with { Job = ArmJob.KeepStocked };
        arm.ExtractionEnabled = true;
        arm.settings.filter.SetDisallowAll();
        Advance(ArmCycles);
        Check(Lying(input) == 75 && arm.Status().Mood == Building_ItemPuller.ArmMood.Stuck,
            $"An empty filter is reported: {arm.Status().Text}");
        arm.settings.filter.SetAllowAll(null);
        Advance(ArmCycles);
        Check(Lying(output) == 20 && Lying(input) == 55, $"The arm keeps 20 at the output: {Lying(output)}");
        Stack(output).SplitOff(7).Destroy();
        Advance(ArmCycles);
        Check(Lying(output) == 20 && Lying(input) == 48, $"The arm brings only what is missing: {Lying(output)}");

        // The whole zone counts, and each kind of item on its own.
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        foreach (int z in new[] { 0, -1, 1 }) zone.AddCell(output + new IntVec3(0, 0, z));
        Put(ThingDefOf.Steel, 15, output + IntVec3.North);
        Clear(input);
        Put(ThingDefOf.WoodLog, 75, input);
        arm.Rule = arm.Rule.WithAmount(40);
        Advance(ArmCycles);
        Check(Zoned(ThingDefOf.WoodLog) == 40, $"Wood has its own count: {Zoned(ThingDefOf.WoodLog)}");
        Clear(input);
        Put(ThingDefOf.Steel, 75, input);
        Advance(ArmCycles);
        Check(Zoned(ThingDefOf.Steel) == 40 && Lying(input) == 70, $"The whole stockpile counts: {Zoned(ThingDefOf.Steel)}");
        zone.Delete(false);
        foreach (int z in new[] { 0, -1, 1 }) Clear(output + new IntVec3(0, 0, z));
        Clear(input);

        arm.Rule = arm.Rule with { Job = ArmJob.Batches };
        Put(ThingDefOf.Steel, 15, input);
        Advance(ArmCycles);
        Check(Lying(input) == 15 && Lying(output) == 0, "A small stack waits");
        Put(ThingDefOf.Steel, 15, input);
        Advance(ArmCycles);
        Check(Lying(input) == 10 && Lying(output) == 20, $"The batch is exact: {Lying(output)}");
        arm.Rule = arm.Rule with { Smaller = true };
        Advance(ArmCycles);
        Check(Lying(input) == 0 && Lying(output) == 30, "Smaller stacks move on request");
        Clear(output);
        arm.Destroy();

        int Zoned(ThingDef def) => zone.AllSlotCells().SelectMany(c => c.GetThingList(map))
            .Sum(t => t.def == def ? t.stackCount : 0);
    }

    // A belt leads into the arm.
    private void ArmsAndBelts()
    {
        var belt = Belt(At(-2, 10));
        var arm = Arm(At(-1, 10));
        var output = arm.Position + IntVec3.East;
        belt.AcceptsThing(New(ThingDefOf.Steel, 45));
        Advance(ArmCycles);
        Check(belt.Carrying()?.stackCount == 45 && arm.ArmCargo == null && Around(arm.Position) == 0,
            "A switched-off arm takes nothing from a belt");
        arm.Rule = arm.Rule with { Job = ArmJob.Batches };
        arm.ExtractionEnabled = true;
        Advance(2 * ArmCycles);
        Check(Lying(output) == 40 && belt.Carrying()?.stackCount == 5, $"The arm splits the load of a belt: {Lying(output)}");
        arm.Rule = (arm.Rule with { Job = ArmJob.KeepStocked }).WithAmount(43);
        Advance(ArmCycles);
        Check(Lying(output) == 43 && belt.Carrying()?.stackCount == 2, $"The belt keeps the rest: {Lying(output)}");
        belt.GetDirectlyHeldThings().ClearAndDestroyContents();
        Clear(output);
        belt.Destroy();
        arm.Destroy();
    }

    private void CollectingBelts()
    {
        var line = Enumerable.Range(0, 4).Select(i => Belt(At(-10 + i, 0))).ToArray();
        var (first, collector) = (line[0], line[2]);
        var end = At(-6, 0);
        collector.Batch = BeltBatch.Default with { Mode = BatchMode.CollectAmount, Timed = false };

        Send(ThingDefOf.Steel, 8);
        Send(ThingDefOf.Steel, 8);
        Check(collector.Carrying()?.stackCount == 16 && collector.Collecting && Lying(end) == 0, "A belt collects two loads");
        Send(ThingDefOf.Steel, 8);
        Advance(240);
        Check(collector.Carrying() == null && Lying(end) == 24, $"The batch leaves in one stack: {Lying(end)}");
        Clear(end);

        // Wood cannot join the steel, so the steel makes room.
        Send(ThingDefOf.Steel, 5);
        Send(ThingDefOf.WoodLog, 5);
        Advance(240);
        Check(Lying(end) == 5 && Stack(end).def == ThingDefOf.Steel && collector.Carrying()?.def == ThingDefOf.WoodLog,
            "Another item sends the batch");
        Clear(end);
        collector.Batch = collector.Batch with { Mode = BatchMode.PassThrough };
        Advance(240);
        Check(Lying(end) == 5 && collector.Carrying() == null, "A belt that no longer collects lets the stack go");
        Clear(end);

        collector.Batch = (collector.Batch with { Mode = BatchMode.CollectAmount, Timed = true }).WithSeconds(5);
        Send(ThingDefOf.Steel, 5);
        Check(collector.Collecting && Lying(end) == 0, "An incomplete batch waits for the timer");
        Advance(480);
        Check(Lying(end) == 5 && collector.Carrying() == null, "The timer sends an incomplete batch");
        Clear(end);

        collector.Batch = collector.Batch with { Mode = BatchMode.FillStack, Timed = false };
        Send(ThingDefOf.Steel, 60);
        Check(collector.Collecting, "A stack of 60 is not full");
        Send(ThingDefOf.Steel, 60);
        Advance(240);
        Check(Lying(end) == 75 && line.Sum(b => b.Carrying()?.stackCount ?? 0) == 45, $"A full stack leaves: {Lying(end)}");
        Clear(end);
        foreach (var belt in line)
        {
            belt.GetDirectlyHeldThings().ClearAndDestroyContents();
            belt.Destroy();
        }

        // The collecting belt is the only exit of a turntable, which gives away whole stacks.
        var feed = Belt(At(-10, -6));
        var table = (Building_BeltSplitter)Belt(At(-9, -6), "PRF_Conveyor_Splitter_I");
        var slow = Belt(At(-8, -6));
        slow.Batch = BeltBatch.Default with { Mode = BatchMode.CollectAmount, Timed = false };
        int sent = 0;
        for (int i = 0; i < 1200; i++)
        {
            if (feed.Carrying() == null && sent < 5 && feed.AcceptsThing(New(ThingDefOf.Steel, 10))) sent++;
            Advance(1);
        }
        int arrived = Lying(At(-7, -6)), waiting = new[] { feed, table, slow }.Sum(b => b.Carrying()?.stackCount ?? 0);
        Check(sent == 5 && arrived >= 40 && arrived + waiting == 50, $"A turntable feeds a collecting belt: {arrived} + {waiting}");
        foreach (var belt in new[] { feed, table, slow })
        {
            belt.GetDirectlyHeldThings().ClearAndDestroyContents();
            belt.Destroy();
        }
        Clear(At(-7, -6));

        void Send(ThingDef def, int count)
        {
            if (!first.AcceptsThing(New(def, count))) throw new InvalidOperationException("The first belt is busy");
            Advance(240);
        }
    }

    private void SavedBatches()
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var (arm, other) = (Arm(At(5, 10)), Arm(At(5, 6)));
        var (belt, next) = (Belt(At(5, 0)), Belt(At(5, -4)));
        arm.Rule = new ArmRule(ArmJob.Batches, 33, 1, true);
        belt.Batch = new BeltBatch(BatchMode.CollectAmount, 44, false, 7);
        Copy(arm, other);
        Copy(belt, next);
        Check(other.Rule == arm.Rule && next.Batch == belt.Batch, "Copied settings include the job and the batch");

        belt.AcceptsThing(New(ThingDefOf.Steel, 9));
        Advance(120);
        string saved = Scribe.saver.DebugOutputFor(arm), held = Scribe.saver.DebugOutputFor(belt);
        Check(saved.Contains("<rfeArmJob>Batches</rfeArmJob>") && saved.Contains("<rfeArmKeep>33</rfeArmKeep>") &&
            saved.Contains("<takeSingleItems>True</takeSingleItems>"), "The job is saved together with the old field");
        Check(belt.Collecting && held.Contains("<rfeBatch>CollectAmount</rfeBatch>") &&
            held.Contains("<rfeBatchAmount>44</rfeBatchAmount>") && held.Contains("<rfeBatchTick>"), "The batch is saved");
        belt.GetDirectlyHeldThings().ClearAndDestroyContents();
        foreach (var thing in new Thing[] { arm, other, belt, next }) thing.Destroy();

        static void Copy(Building from, Building to)
        {
            var type = typeof(Building_ItemPuller).Assembly.GetType("ProjectRimFactory.Common.MachineSettings.MachineSettingsSnapshot", true);
            var snapshot = type.GetConstructors(any).Single().Invoke([from]);
            foreach (var part in (IEnumerable)type.GetField("Parts", any).GetValue(snapshot))
                if (((Func<Building, bool>)part.GetType().GetProperty("Supports", any).GetValue(part))(to))
                    ((Func<Building, bool>)part.GetType().GetProperty("Apply", any).GetValue(part))(to);
        }
    }

    // Takes from the west and delivers to the east.
    private Building_ItemPuller Arm(IntVec3 cell)
    {
        var arm = (Building_ItemPuller)Spawn("PRF_SimplePuller_II", cell);
        arm.settings.filter.SetAllowAll(null);
        return arm;
    }

    private Building_BeltConveyor Belt(IntVec3 cell, string name = "PRF_Conveyor_Simple_I") =>
        (Building_BeltConveyor)Spawn(name, cell);

    private Thing Spawn(string name, IntVec3 cell)
    {
        Place("PowerConduit", cell);
        var made = ThingMaker.MakeThing(ThingDef.Named(name));
        made.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(made, cell, map, Rot4.East);
        made.TryGetComp<CompPowerTrader>().PowerOn = true;
        return made;
    }

    private static Thing New(ThingDef def, int count)
    {
        var item = ThingMaker.MakeThing(def);
        item.stackCount = count;
        return item;
    }

    private void Put(ThingDef def, int count, IntVec3 cell)
    {
        var item = New(def, count);
        if (Stack(cell) is { } there) there.TryAbsorbStack(item, true);
        else GenSpawn.Spawn(item, cell, map);
    }

    private Thing Stack(IntVec3 cell) =>
        cell.GetThingList(map).FirstOrDefault(t => t.def.category == ThingCategory.Item);

    private int Lying(IntVec3 cell) =>
        cell.GetThingList(map).Sum(t => t.def.category == ThingCategory.Item ? t.stackCount : 0);

    private int Around(IntVec3 cell) => GenAdj.CellsAdjacent8Way(new TargetInfo(cell, map)).Append(cell).Sum(Lying);

    private void Clear(IntVec3 cell)
    {
        foreach (var thing in cell.GetThingList(map).ToArray())
            if (thing.def.category == ThingCategory.Item) thing.Destroy();
    }
}
