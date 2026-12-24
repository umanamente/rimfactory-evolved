using System.Collections;
using System.Reflection;
using ProjectRimFactory;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Industry;
using ProjectRimFactory.Industry.UI;
using ProjectRimFactory.Storage;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimFactory.MachineTests;

// A port never works across maps. Its link sleeps and wakes up when both buildings are on one map again.
public sealed partial class MachineTests
{
    private const string DigitalName = "PRF_DigitalStorageUnit_I";
    private Map secondMap;

    private void PortsOnAnotherMap()
    {
        PrepareMap();
        var first = map;
        if (!TileFinder.TryFindPassableTileWithTraversalDistance(first.Tile, 2, 12, out var tile,
            t => TileFinder.IsValidTileForNewSettlement(t) && !Find.WorldObjects.AnyWorldObjectAt(t)))
            throw new InvalidOperationException("No second settlement tile.");
        var home = SettleUtility.AddNewHome(tile, Faction.OfPlayer);
        secondMap = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(90, 1, 90), home.def);
        try
        {
            foreach (string name in new[] { ArchiveName, DigitalName })
            {
                string label = name == ArchiveName ? "Archive" : "Digital";
                Section(label, () => StorageMoves(name, label));
                Section(label, () => PortsMove(name, label));
                Section(label, () => StorageIsPacked(name, label));
                Section(label, () => SavedAsleep(name, label));
                Section(label, () => StorageIsDestroyed(name, label));
            }
            Section("Smart port", SmartPortAsleep);
            Section("Duplicator", DuplicatorAsleep);
            Section("Ship", ShipMovesArchive);
        }
        finally
        {
            Section("Lost map", () => MapIsLost(home));
            map = first;
        }
    }

    private sealed record Linked(Building Store, Building_StorageUnitIOBase[] Outputs, Building_StorageUnitIOBase Input)
    {
        internal ILinkableStorageParent Unit => (ILinkableStorageParent)Store;
        internal IEnumerable<Building_StorageUnitIOBase> All => Outputs.Append(Input);
        internal int Links => All.Count(p => p.BoundStorageUnit == Store);
        internal int Gold => Unit.StoredItems.Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);
    }

    private Linked BuildLinked(string name)
    {
        PrepareMap();
        ClearSecond();
        var store = (Building)Place(name, At(0, 0));
        store.PostMapInit();
        Power(store, true);
        var pusher = (Building_StorageUnitIOBase)Place("PRF_IOPPusher_I", At(14, 0));
        var set = new Linked(store, [LinkedPort(8, StorageIOMode.Output), LinkedPort(10, StorageIOMode.Output), pusher],
            LinkedPort(12, StorageIOMode.Input));
        foreach (var port in set.All)
        {
            port.BoundStorageUnit = set.Unit;
            Power(port, true);
            if (port == set.Input) continue;
            port.GetStoreSettings().filter.SetDisallowAll();
            port.GetStoreSettings().filter.SetAllow(ThingDefOf.Gold, true);
        }
        return set;

        Building_StorageUnitIOBase LinkedPort(int x, StorageIOMode mode)
        {
            var port = (Building_StorageUnitIOBase)Place("PRF_IOPort_I", At(x, 0));
            port.IOMode = mode;
            return port;
        }
    }

    private void ClearSecond()
    {
        foreach (var cell in CellRect.CenteredOn(secondMap.Center, 18))
        {
            secondMap.roofGrid.SetRoof(cell, null);
            foreach (var thing in cell.GetThingList(secondMap).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Plant && !thing.Destroyed)
                    thing.DeSpawn();
            secondMap.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }
    }

    // Reports the exception as a result, so that the later checks still run.
    private Exception Move(Thing thing, IntVec3 cell, Map to)
    {
        if (thing.Spawned) thing.DeSpawn();
        Exception failure = null;
        try { GenSpawn.Spawn(thing, cell, to, thing.Rotation); }
        catch (Exception e) { Report((failure = e).ToString()); }
        if (to != map) GenSpawn.Spawn(ThingMaker.MakeThing(ThingDef.Named("PowerConduit")), cell, to);
        Power(thing, true);
        return failure;
    }

    // Counts one port in the list of its storage unit.
    private static int Registered(object store, Thing port)
    {
        object list = store;
        while (list is not IList)
        {
            FieldInfo field = null;
            for (var type = list.GetType(); type != null && field == null; type = type.BaseType)
                field = type.GetField("ports", BindingFlags.Instance | BindingFlags.NonPublic);
            list = field.GetValue(list);
        }
        return ((IList)list).Cast<object>().Count(p => p == port);
    }

    private static bool Far(Thing port) => port.GetInspectString().Contains("RFE_Ports_Far".Translate()) && "RFE_Ports_Far".CanTranslate();

    private bool Attracts(Building_StorageUnitIOBase port)
    {
        var wood = Stack(ThingDefOf.WoodLog, 3);
        GenSpawn.Spawn(wood, port.Position + new IntVec3(0, 0, -2), port.Map);
        bool found = ((IHaulDestination)port).HaulDestinationEnabled && port.Accepts(wood) &&
            StoreUtility.TryFindBestBetterStoreCellFor(wood, null, port.Map, StoragePriority.Unstored, Faction.OfPlayer, out var cell) &&
            cell == port.Position;
        wood.Destroy();
        return found;
    }

    private static int On(Building_StorageUnitIOBase port)
    {
        var cell = port is Building_IOPusher ? port.Position + port.Rotation.FacingCell : port.Position;
        return cell.GetThingList(port.Map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);
    }

    // Storage and ports are on different maps now. Leaves the storage unit empty.
    private void CheckAsleep(Linked set, string label)
    {
        set.Unit.HandleNewItem(Stack(ThingDefOf.Gold, 90));
        var wood = Stack(ThingDefOf.WoodLog, 12);
        GenSpawn.Spawn(wood, set.Input.Position, set.Input.Map);
        Advance(120);
        Record(set.Links == 4, $"{label}: every link is kept ({set.Links} of 4)");
        Record(set.Gold == 90 && set.Outputs.All(p => On(p) == 0), $"{label}: ports and the pusher bring nothing ({set.Gold} of 90 left)");
        Record(wood.Spawned && wood.stackCount == 12 && wood.Map == set.Input.Map, $"{label}: the input port sends nothing");
        Record(!Attracts(set.Input), $"{label}: the input port attracts no haulers");
        Record(set.All.All(Far), $"{label}: every port says that the storage unit is too far away");
        if (!wood.Destroyed) wood.Destroy();
        bool ejected = false;
        if (set.Unit.StoredItems.FirstOrDefault() is { } stack) ejected = set.Outputs[0].OutputItem(stack);
        Record(!ejected && set.Gold == 90, $"{label}: the port window cannot take an item out");
        Empty(set);
    }

    private static void Empty(Linked set)
    {
        foreach (var item in set.Unit.StoredItems.ToArray()) item.Destroy();
    }

    // Storage and ports are together again.
    private void CheckAwake(Linked set, string label)
    {
        int limit = ThingDefOf.Gold.stackLimit, gold = set.Outputs.Length * limit;
        foreach (var _ in set.Outputs) set.Unit.HandleNewItem(Stack(ThingDefOf.Gold, limit));
        Advance(120);
        int registered = set.All.Count(p => Registered(set.Store, p) == 1);
        Record(set.Links == 4 && registered == 4, $"{label}: every port is linked once ({set.Links} links, {registered} in the list)");
        int total = set.Outputs.Sum(On) + set.Gold;
        Record(set.Outputs.All(p => On(p) > 0) && total == gold, $"{label}: the ports deliver again, no gold is lost ({total} of {gold})");
        Record(Attracts(set.Input), $"{label}: the input port attracts haulers");
        var jade = Stack(ThingDefOf.Jade, 7);
        GenSpawn.Spawn(jade, set.Input.Position, set.Input.Map);
        Advance(20);
        Record(set.Unit.StoredItems.Where(t => t.def == ThingDefOf.Jade).Sum(t => t.stackCount) == 7, $"{label}: the input port works again");
        Record(!set.All.Any(Far), $"{label}: the message is gone");
    }

    private void ClearLinked(Linked set)
    {
        Empty(set);
        foreach (var port in set.All.Where(p => !p.Destroyed)) port.Destroy();
        if (!set.Store.Destroyed) set.Store.Destroy();
        foreach (var place in new[] { map, secondMap })
            foreach (var def in new[] { ThingDefOf.Gold, ThingDefOf.Jade, ThingDefOf.WoodLog })
                foreach (var thing in place.listerThings.ThingsOfDef(def).ToArray()) thing.Destroy();
    }

    private void StorageMoves(string name, string label)
    {
        var set = BuildLinked(name);
        var failure = Move(set.Store, secondMap.Center, secondMap);
        Record(failure == null, $"{label} moves: it appears on another map without an error" + (failure == null ? "" : $" ({failure.GetType().Name})"));
        CheckAsleep(set, label + " moves");
        failure = Move(set.Store, At(0, 0), map);
        Record(failure == null, $"{label} returns: no error");
        CheckAwake(set, label + " returns");
        ClearLinked(set);
    }

    private void PortsMove(string name, string label)
    {
        var set = BuildLinked(name);
        var cells = set.All.Select(p => p.Position).ToArray();
        foreach (var port in set.All) Move(port, secondMap.Center + (port.Position - map.Center), secondMap);
        CheckAsleep(set, label + ", ports move");
        int i = 0;
        foreach (var port in set.All) Move(port, cells[i++], map);
        CheckAwake(set, label + ", ports return");
        ClearLinked(set);
    }

    private void StorageIsPacked(string name, string label)
    {
        var set = BuildLinked(name);
        var box = set.Store.MakeMinified();
        Advance(20);
        Record(set.Links == 4 && set.All.All(Far) && !Attracts(set.Input), $"{label} packed: the ports sleep");
        var store = box.InnerThing;
        box.InnerThing = null;
        box.Destroy();
        var output = set.Outputs[0].MakeMinified();
        var port = output.InnerThing;
        output.InnerThing = null;
        output.Destroy();
        Move(store, At(0, 0), map);
        Move(port, At(8, 0), map);
        CheckAwake(set, label + " and a port placed again");
        ClearLinked(set);
    }

    private void SavedAsleep(string name, string label)
    {
        var set = BuildLinked(name);
        var things = set.All.Cast<Thing>().Prepend(set.Store).ToList();
        var cells = things.Select(t => t.Position).ToArray();
        foreach (var thing in things) thing.DeSpawn();
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "asleep.xml");
        Scribe.saver.InitSaving(file, "asleep");
        try { Scribe_Collections.Look(ref things, "things", LookMode.Deep); }
        finally { Scribe.saver.FinalizeSaving(); }
        List<Thing> loaded = null;
        Scribe.loader.InitLoading(file);
        try { Scribe_Collections.Look(ref loaded, "things", LookMode.Deep); }
        finally { Scribe.loader.FinalizeLoading(); }
        File.Delete(file);
        foreach (var thing in things) thing.Destroy();

        var ports = loaded.Skip(1).Cast<Building_StorageUnitIOBase>().ToArray();
        var copy = new Linked((Building)loaded[0], ports[..3], ports[3]);
        Move(copy.Store, secondMap.Center, secondMap);
        for (int i = 1; i < loaded.Count; i++) Move(loaded[i], cells[i], map);
        CheckAsleep(copy, label + " loaded");
        Move(copy.Store, cells[0], map);
        CheckAwake(copy, label + " loaded and returned");
        ClearLinked(copy);
    }

    private void StorageIsDestroyed(string name, string label)
    {
        var set = BuildLinked(name);
        Move(set.Store, secondMap.Center, secondMap);
        set.Store.Destroy();
        Advance(20);
        int left = set.All.Count(p => p.StoredLink() != null);
        Record(left == 0 && !set.All.Any(Far), $"{label} destroyed on another map: every link is gone ({left} left)");
        ClearLinked(set);
    }

    // The same cell on another map must not look like a cell of the linked storage unit.
    private void SmartPortAsleep()
    {
        PrepareMap();
        ClearSecond();
        var store = (Building_MassStorageUnit)Place(DigitalName, At(0, 0));
        store.PostMapInit();
        var port = (Building_AdvancedStorageUnitIOPort)Place("PRF_IOPort_II", At(8, 0));
        port.BoundStorageUnit = store;
        Power(port, true);
        Power(store, true);
        Record(Serving() == port, "Smart port: it serves its storage unit");
        Move(store, secondMap.Center, secondMap);
        store.HandleNewItem(Stack(ThingDefOf.Gold, 20));
        var gold = store.StoredItems[0];
        Record(Serving() == null, "Smart port: no colonist is sent to a sleeping port");
        Record(!AdvancedIO_PatchHelper.CanMoveItem(port, gold) && !AdvancedIO_PatchHelper.CanMoveItem(port, store.Position),
            "Smart port: a sleeping port reaches no item and no cell");
        port.AddItemToQueue(gold);
        port.PlaceThingNow(gold);
        Advance(20);
        Record(gold.Map == secondMap && gold.Position == store.Position, "Smart port: an ordered item stays on its map");
        Record(Far(port), "Smart port: it says that the storage unit is too far away");
        // The return of power refreshes the port while it sleeps.
        var filter = port.GetStoreSettings();
        Power(port, false);
        Power(port, true);
        gold.Destroy();
        Move(store, At(0, 0), map);
        Advance(20);
        Record(port.GetStoreSettings() == filter && Serving() == port, "Smart port: it wakes up with its own filter");
        port.Destroy();
        store.Destroy();

        Building_AdvancedStorageUnitIOPort Serving() =>
            AdvancedIO_PatchHelper.GetOrderedAdvancedIOPorts(map, At(0, 0), At(0, 0)).FirstOrDefault().Value;
    }

    private void DuplicatorAsleep()
    {
        PrepareMap();
        ClearSecond();
        // The mod defines neither the paperclip nor the building now. The test supplies both.
        var original = PRFDefOf.Paperclip;
        var clips = PRFDefOf.Paperclip ??= ThingDefOf.Jade;
        var store = (Building_MassStorageUnit)Place(DigitalName, At(0, 0));
        store.PostMapInit();
        Power(store, true);
        var def = (ThingDef)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(ThingDef.Named("Column"), null);
        def.defName = "RFE_TestDuplicator";
        def.thingClass = typeof(Building_PaperclipDuplicator);
        var device = (Building_PaperclipDuplicator)ThingMaker.MakeThing(def, ThingDefOf.Steel);
        device.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(device, At(8, 0), map);
        device.BoundStorageUnit = store;
        device.DepositPaperclips(500);
        Find.Selector.ClearSelection();
        Find.Selector.Select(device, false, false);
        Request(false, 40);
        Record(Clips() == 40, $"Duplicator: it works on the same map ({Clips()} of 40)");
        Move(store, secondMap.Center, secondMap);
        foreach (var item in store.StoredItems.ToArray()) item.Destroy();
        store.HandleNewItem(Stack(clips, 30));
        long before = device.PaperclipsActual;
        Request(false, 40);
        Request(true, 30);
        Record(Clips() == 30 && device.PaperclipsActual == before, $"Duplicator: it reaches no storage unit on another map ({Clips()} of 30)");
        Record("RFE_Duplicator_Far".CanTranslate() && device.GetInspectString().Contains("RFE_Duplicator_Far".Translate()),
            "Duplicator: it says that the storage unit is too far away");
        Find.Selector.ClearSelection();
        foreach (var item in store.StoredItems.ToArray()) item.Destroy();
        device.Destroy();
        store.Destroy();
        PRFDefOf.Paperclip = original;

        int Clips() => store.StoredItems.Where(t => t.def == clips).Sum(t => t.stackCount);

        void Request(bool deposit, int amount)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var tab = new ITab_PaperclipDuplicator();
            tab.GetType().GetField("deposit", hidden).SetValue(tab, deposit);
            tab.GetType().GetField("amountTextArea", hidden).SetValue(tab, amount.ToString());
            tab.GetType().GetMethod("HandleDepositWithdrawRequest", hidden).Invoke(tab, null);
        }
    }

    // Uses the switch that the mod reads while a ship moves. It needs no ship mod.
    private void ShipMovesArchive()
    {
        var set = BuildLinked(ArchiveName);
        var archive = (Building_ColdStorage)set.Store;
        const int stacks = 500;
        foreach (var port in set.All) Power(port, false);
        Fill(archive, stacks, i => Stack(ThingDefOf.Jade, 1 + i % 50));
        int jade = Held(archive, ThingDefOf.Jade);
        var flag = typeof(ProjectRimFactory_ModComponent).GetField("ModSupport_SOS2_MoveShipFlagGetter", BindingFlags.Static | BindingFlags.NonPublic);
        var previous = flag.GetValue(null);
        flag.SetValue(null, typeof(MachineTests).GetMethod(nameof(ShipMoves), BindingFlags.Static | BindingFlags.NonPublic));
        Exception failure;
        try { failure = Move(archive, secondMap.Center, secondMap); }
        finally { flag.SetValue(null, previous); }
        Record(failure == null, "Ship: the archive arrives without an error");
        Record(archive.StoredItemsCount == stacks && Held(archive, ThingDefOf.Jade) == jade && OnMap(ThingDefOf.Jade) == 0,
            $"Ship: all {stacks} stacks arrive ({archive.StoredItemsCount}, {Held(archive, ThingDefOf.Jade)} of {jade} pieces)");
        int here = map.GetComponent<PRFMapComponent>().ColdStorageBuildings.Count(b => b == archive);
        int there = secondMap.GetComponent<PRFMapComponent>().ColdStorageBuildings.Count(b => b == archive);
        Record(here == 0 && there == 1, $"Ship: the archive is registered once ({here} and {there})");
        ClearLinked(set);
    }

    private static bool ShipMoves() => true;

    private void MapIsLost(MapParent home)
    {
        var sets = new[] { BuildLinked(ArchiveName), null };
        sets[1] = sets[0] with { Store = (Building)Place(DigitalName, At(0, 10)) };
        sets[1].Outputs[0].BoundStorageUnit = sets[1].Unit;
        Move(sets[0].Store, secondMap.Center, secondMap);
        Move(sets[1].Store, secondMap.Center + new IntVec3(0, 0, 10), secondMap);
        home.Destroy();
        Advance(20);
        int left = sets[0].All.Count(p => p.StoredLink() != null);
        Record(!Find.Maps.Contains(secondMap) && left == 0, $"Lost map: every link is gone ({left} left)");
        foreach (var port in sets[0].All) port.Destroy();
    }
}

file static class PortReading
{
    // The public property hides nothing, but older code keeps a link to a destroyed building. Read the field.
    internal static object StoredLink(this Building_StorageUnitIOBase port) =>
        typeof(Building_StorageUnitIOBase).GetField("linkedStorageParentBuilding", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(port);
}
