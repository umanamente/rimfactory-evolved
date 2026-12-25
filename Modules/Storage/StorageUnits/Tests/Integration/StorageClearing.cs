using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Taking a storage unit apart must never cost the player anything that they did not agree to lose.
// This file also compiles against a version without the choice. There an answer changes nothing.
public sealed partial class MachineTests
{
    partial void AnswerClearing(Building storage, string answer);
    partial void ClearingState();
    partial void ClearingTiming();

    private void StorageClearing()
    {
        foreach (string unit in new[] { ArchiveName, DigitalName })
        {
            string name = unit == ArchiveName ? "Archive" : "Digital";
            Section($"{name}: wait", () => ClearingWait(name, unit));
            Section($"{name}: unload", () => ClearingUnload(name, unit));
            Section($"{name}: no room", () => ClearingNoRoom(name, unit));
            Section($"{name}: destroy", () => ClearingDestroy(name, unit));
            Section($"{name}: cancel", () => ClearingCancel(name, unit));
            Section($"{name}: pack and move", () => ClearingPack(name, unit));
            Section($"{name}: other ways to go", () => ClearingOtherWays(name, unit));
        }
        Section("Ports", ClearingPorts);
        Section("Several", ClearingSeveral);
        Section("State", () => ClearingState());
    }

    private void StorageClearingTiming() => Section("Timing", () => ClearingTiming());

    private Building Storage(string unit, IntVec3 cell, int stacks, Func<int, Thing> make = null)
    {
        make ??= Mixed;
        if (unit == ArchiveName)
        {
            var archive = Archive(cell);
            Fill(archive, stacks, make);
            return archive;
        }
        var digital = (Building_MassStorageUnitPowered)Place(unit, cell);
        digital.PostMapInit();
        Power(digital, true);
        for (int i = 0; i < stacks; i++) digital.HandleNewItem(make(i));
        return digital;
    }

    // Every tenth one has its own quality and its own damage. A merge would lose both.
    private static Thing Mixed(int i)
    {
        var def = (i % 3) switch { 0 => ThingDefOf.Steel, 1 => ThingDefOf.WoodLog, _ => ThingDefOf.Cloth };
        if (i % 10 != 0) return Stack(def, def.stackLimit);
        var item = ThingMaker.MakeThing(ThingDefOf.MeleeWeapon_Knife, ThingDefOf.Steel);
        item.TryGetComp<CompQuality>().SetQuality((QualityCategory)(i / 10 % 7), ArtGenerationContext.Outsider);
        item.HitPoints = Math.Max(1, item.MaxHitPoints - i / 10 % 40);
        return item;
    }

    private static List<Thing> Inside(Building storage) => storage switch
    {
        Building_ColdStorage archive => archive.StoredItems,
        Building_MassStorageUnit digital => digital.StoredItems,
        _ => []
    };

    private static string[] Signatures(IEnumerable<Thing> items) => items.Select(t =>
        $"{t.def.defName}*{t.stackCount} {(t.TryGetQuality(out var q) ? q : null)} {t.HitPoints}").OrderBy(s => s).ToArray();

    // Notes every stack as it lands. Later the weather would damage some of them.
    private Dictionary<Thing, string> Watch(IEnumerable<Thing> items)
    {
        var known = items.ToHashSet();
        var landed = new Dictionary<Thing, string>();
        map.events.ThingSpawned += thing => { if (known.Contains(thing)) landed[thing] = Signatures([thing])[0]; };
        return landed;
    }

    private static bool Same(Dictionary<Thing, string> landed, string[] before) =>
        landed.Values.OrderBy(s => s).SequenceEqual(before);

    private List<Thing> Loose(IEnumerable<Thing> known) => known.Where(t => t.Spawned && t.Map == map).ToList();

    private void Order(Building storage, DesignationDef def) =>
        map.designationManager.AddDesignation(new Designation(storage, def));

    private Pawn Remover()
    {
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        for (int i = 0; i < 50 && (pawn.Downed || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction)); i++)
            pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(pawn, At(4, 4), map);
        pawn.skills.GetSkill(SkillDefOf.Construction).Level = 20;
        pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
        pawn.workSettings.DisableAll();
        pawn.workSettings.SetPriority(WorkTypeDefOf.Construction, 1);
        foreach (var need in pawn.needs.AllNeeds) need.CurLevelPercentage = .95f;
        // The cases before this one decide what time it is. Work at night too.
        for (int hour = 0; hour < 24; hour++) pawn.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
        return pawn;
    }

    // True if the colonist would take the building apart now.
    private static bool Wants(Pawn pawn, Building storage, bool pack = false)
    {
        var giver = (WorkGiver_RemoveBuilding)(pack ? new WorkGiver_Uninstall() : new WorkGiver_Deconstruct());
        return giver.HasJobOnThing(pawn, storage);
    }

    private void ClearingWait(string name, string unit)
    {
        PrepareMap();
        var storage = Storage(unit, At(0, 0), 60);
        var items = Inside(storage).ToList();
        var before = Signatures(items);
        var pawn = Remover();
        Order(storage, DesignationDefOf.Deconstruct);
        Record(!Wants(pawn, storage), $"{name}, wait: nobody starts to take it apart");
        var more = Stack(ThingDefOf.Gold, 5);
        bool takes = storage is ILinkableStorageParent link && link.CanReceiveThing(more);
        Record(!takes, $"{name}, wait: it takes nothing new");
        Advance(1200);
        Record(!storage.Destroyed && Signatures(Inside(storage)).SequenceEqual(before),
            $"{name}, wait: everything is still inside ({Inside(storage).Count} of 60 stacks)");
        Power(storage, false);
        Advance(120);
        Record(!storage.Destroyed && !Wants(pawn, storage), $"{name}, wait: the same without power");
        foreach (var item in Inside(storage).ToArray()) item.Destroy();
        Record(!storage.Destroyed && Wants(pawn, storage), $"{name}, wait: work starts when it is empty");
        Advance(1500);
        Record(storage.Destroyed, $"{name}, wait: the colonist takes the empty storage apart");
    }

    private void ClearingUnload(string name, string unit)
    {
        PrepareMap();
        // Places that have another purpose.
        var stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(stockpile);
        var kept = new HashSet<IntVec3>();
        for (int x = 3; x <= 4; x++) for (int z = -2; z <= 0; z++) { stockpile.AddCell(At(x, z)); kept.Add(At(x, z)); }
        var field = new Zone_Growing(map.zoneManager);
        map.zoneManager.RegisterZone(field);
        foreach (int z in new[] { 3, 4 }) { map.terrainGrid.SetTerrain(At(0, z), TerrainDefOf.Soil); field.AddCell(At(0, z)); kept.Add(At(0, z)); }
        Place("PRF_Conveyor_Simple_I", At(-3, 0)); kept.Add(At(-3, 0));
        Place("Door", At(-3, 2)); kept.Add(At(-3, 2));
        map.terrainGrid.SetTerrain(At(-3, 3), TerrainDefOf.WaterShallow); kept.Add(At(-3, 3));
        var bench = (Building)Place("TableMachining", At(0, -5)); kept.Add(bench.InteractionCell);
        var blueprint = GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, At(-4, 0), map, Rot4.North, Faction.OfPlayer, ThingDefOf.Steel);
        kept.Add(blueprint.Position);
        var lying = Stack(ThingDefOf.Gold, 3);
        GenSpawn.Spawn(lying, At(-4, 2), map); kept.Add(lying.Position);

        var storage = Storage(unit, At(0, 0), 240);
        var items = Inside(storage).ToList();
        var before = Signatures(items);
        var landed = Watch(items);
        Order(storage, DesignationDefOf.Deconstruct);
        Advance(1);
        AnswerClearing(storage, "Unload");
        int most = 0;
        for (int i = 0, last = Loose(items.Where(t => t.Position != storage.Position)).Count; i < 30; i++)
        {
            Advance(1);
            int now = Loose(items.Where(t => t.Position != storage.Position)).Count;
            most = Math.Max(most, now - last);
            last = now;
        }
        int half = Inside(storage).Count;
        Record(half is > 0 and < 240 && most is > 0 and <= 4, $"{name}, unload: little by little ({half} left, at most {most} in a tick)");
        AnswerClearing(storage, "Wait");
        Advance(60);
        Record(half < 240 && Inside(storage).Count == half, $"{name}, stop: the rest stays inside ({Inside(storage).Count} of {half})");
        AnswerClearing(storage, "Unload");
        Advance(120);
        var outside = Loose(items);
        Record(outside.Count == 240 && Same(landed, before), $"{name}, unload: every stack comes out as it was ({outside.Count} of 240)");
        Record(outside.Count > 0 && outside.Select(t => t.Position).Distinct().Count() == outside.Count, $"{name}, unload: one stack in each cell");
        Record(outside.Count > 0 && outside.All(t => !kept.Contains(t.Position)), $"{name}, unload: zones, doors, water, belts, benches and plans stay free");
        Record(outside.Count > 0 && outside.All(t => !t.IsForbidden(Faction.OfPlayer)), $"{name}, unload: nothing is forbidden");
        int far = outside.Count == 0 ? 0 : outside.Max(t => t.Position.DistanceToSquared(storage.Position));
        Record(far is > 0 and < 144, $"{name}, unload: the nearest cells come first ({Math.Sqrt(far):0.0} cells)");
        var pawn = Remover();
        Record(!storage.Destroyed && Wants(pawn, storage), $"{name}, unload: then the work starts");
        foreach (var item in Loose(items)) item.Destroy();
    }

    private void ClearingNoRoom(string name, string unit)
    {
        PrepareMap();
        foreach (var cell in CellRect.CenteredOn(At(0, 0), 4).EdgeCells)
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Steel), cell, map);
        var storage = Storage(unit, At(0, 0), 60);
        var items = Inside(storage).ToList();
        var before = Signatures(items);
        var landed = Watch(items);
        Order(storage, DesignationDefOf.Deconstruct);
        Advance(1);
        AnswerClearing(storage, "Unload");
        Advance(200);
        // 7 by 7 cells inside the walls without the storage.
        Record(Inside(storage).Count == 20, $"{name}, no room: the rest stays inside ({Inside(storage).Count} of 20 stacks)");
        Record(!Wants(Remover(), storage), $"{name}, no room: nobody takes it apart");
        Record(landed.Values.Concat(Signatures(Inside(storage))).OrderBy(s => s).SequenceEqual(before), $"{name}, no room: nothing is lost");
        At(0, 4).GetEdifice(map).Destroy();
        Advance(800);
        Record(Inside(storage).Count == 0 && Loose(items).Count == 60, $"{name}, no room: it goes on when there is a way out");
        foreach (var item in Loose(items)) item.Destroy();
    }

    private void ClearingDestroy(string name, string unit)
    {
        PrepareMap();
        var storage = Storage(unit, At(0, 0), 300);
        var items = Inside(storage).ToList();
        Order(storage, DesignationDefOf.Deconstruct);
        Advance(1);
        AnswerClearing(storage, "Destroy");
        Advance(2);
        int left = Inside(storage).Count;
        Record(left is > 0 and < 300, $"{name}, destroy: in portions ({left} of 300 left after two ticks)");
        Advance(30);
        Record(!storage.Destroyed && Inside(storage).Count == 0 && items.All(t => t.Destroyed), $"{name}, destroy: only after the answer of the player");
        Record(!storage.Destroyed && Wants(Remover(), storage), $"{name}, destroy: then the work starts");
    }

    private void ClearingCancel(string name, string unit)
    {
        PrepareMap();
        var storage = Storage(unit, At(0, 0), 100);
        var items = Inside(storage).ToList();
        Order(storage, DesignationDefOf.Deconstruct);
        Advance(1);
        AnswerClearing(storage, "Unload");
        Advance(5);
        new Designator_Cancel().DesignateThing(storage);
        Advance(1);
        int left = Inside(storage).Count;
        Advance(30);
        Record(left is > 0 and < 100 && Inside(storage).Count == left, $"{name}, cancel: unloading stops ({Inside(storage).Count} of {left})");
        Record(storage is ILinkableStorageParent link && link.CanReceiveThing(Stack(ThingDefOf.Gold, 5)), $"{name}, cancel: it takes items again");
        Order(storage, DesignationDefOf.Deconstruct);
        Advance(30);
        Record(Inside(storage).Count == left && !Wants(Remover(), storage), $"{name}, cancel: a new order asks again");
        foreach (var item in Loose(items)) item.Destroy();
    }

    private void ClearingPack(string name, string unit)
    {
        PrepareMap();
        var storage = Storage(unit, At(0, 0), 60);
        var before = Signatures(Inside(storage));
        var pawn = Remover();
        Order(storage, DesignationDefOf.Uninstall);
        Record(!Wants(pawn, storage, pack: true), $"{name}, pack: nobody packs it while something is inside");
        Advance(600);
        Record(storage.Spawned && Signatures(Inside(storage)).SequenceEqual(before), $"{name}, pack: everything is still inside ({Inside(storage).Count} of 60)");
        new Designator_Cancel().DesignateThing(storage);
        GenConstruct.PlaceBlueprintForReinstall(storage, At(8, 0), map, Rot4.North, Faction.OfPlayer);
        Advance(900);
        Record(storage.Spawned && storage.Position == At(0, 0) && Signatures(Inside(storage)).SequenceEqual(before),
            $"{name}, move: it waits as well ({Inside(storage).Count} of 60)");
        foreach (var item in Inside(storage).ToArray()) item.Destroy();
        Advance(2500);
        Record(storage.Spawned && storage.Position == At(8, 0), $"{name}, move: the empty storage goes to its new place");
    }

    private void ClearingOtherWays(string name, string unit)
    {
        foreach (var (way, act) in new (string, Action<Building>)[]
        {
            ("instant deconstruction", b => b.Destroy(DestroyMode.Deconstruct)),
            ("packing by another mod", b => b.MakeMinified()),
            ("destruction by damage", b => b.Destroy(DestroyMode.KillFinalize)),
            ("removal in developer mode", b => b.Destroy())
        })
        {
            PrepareMap();
            var storage = Storage(unit, At(0, 0), 700);
            var items = Inside(storage).ToList();
            var before = Signatures(items);
            var landed = Watch(items);
            act(storage);
            Record(items.All(t => !t.Destroyed), $"{name}, {way}: nothing is lost ({items.Count(t => !t.Destroyed)} of 700)");
            Advance(900);
            var outside = Loose(items);
            Record(outside.Count == 700 && Same(landed, before) &&
                outside.Select(t => t.Position).Distinct().Count() == 700, $"{name}, {way}: everything lies around, one stack in each cell ({outside.Count})");
            foreach (var item in outside) item.Destroy();
        }
    }

    private void ClearingPorts()
    {
        PrepareMap();
        var archive = (Building_ColdStorage)Storage(ArchiveName, At(0, 0), 3, _ => Stack(ThingDefOf.Gold, 100));
        var port = Port(At(6, 0), archive, StorageIOMode.Output);
        Order(archive, DesignationDefOf.Deconstruct);
        int carried = 0;
        for (int i = 0; i < 10 && archive.StoredItems.Count > 0; i++)
        {
            Advance(60);
            foreach (var gold in port.Position.GetThingList(map).Where(t => t.def == ThingDefOf.Gold).ToArray())
            {
                carried += gold.stackCount;
                gold.Destroy();
            }
        }
        Record(carried == 300 && archive.StoredItems.Count == 0, $"Ports: an output port empties the storage while it waits ({carried} of 300)");
    }

    private void ClearingSeveral()
    {
        PrepareMap();
        var first = Storage(ArchiveName, At(-6, 0), 150);
        var second = Storage(DigitalName, At(6, 0), 150);
        var items = Inside(first).Concat(Inside(second)).ToList();
        var before = Signatures(items);
        var landed = Watch(items);
        Order(first, DesignationDefOf.Deconstruct);
        Order(second, DesignationDefOf.Uninstall);
        // The answer can come before the first tick, while the game is paused.
        AnswerClearing(first, "Unload");
        AnswerClearing(second, "Unload");
        Advance(20);
        Record(Inside(first).Count is > 0 and < 150 && Inside(second).Count is > 0 and < 150,
            $"Several: both go on at the same time ({Inside(first).Count} and {Inside(second).Count} left)");
        Advance(200);
        var outside = Loose(items);
        Record(outside.Count == 300 && Same(landed, before) &&
            outside.Select(t => t.Position).Distinct().Count() == 300, $"Several: every stack has its own cell ({outside.Count} of 300)");
        foreach (var item in outside) item.Destroy();
    }
}
