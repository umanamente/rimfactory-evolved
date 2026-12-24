using System.Diagnostics;
using System.Reflection;
using ProjectRimFactory;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimFactory.MachineTests;

// Launches and lands through the routines of the game. Only the cutscene is left out, because it needs a screen.
public sealed partial class MachineTests
{
    private const int ArchiveCargo = 500, DigitalCargo = 200;

    private sealed record Freight(string Name, Building Store, Building_StorageUnitIOBase[] Aboard, Building_StorageUnitIOBase[] Ground)
    {
        internal ILinkableStorageParent Unit => (ILinkableStorageParent)Store;
        internal IEnumerable<Building_StorageUnitIOBase> All => Aboard.Concat(Ground);
    }

    private void StorageOnGravship()
    {
        PrepareMap();
        var first = map;
        if (!TileFinder.TryFindPassableTileWithTraversalDistance(first.Tile, 2, 12, out var tile,
            t => TileFinder.IsValidTileForNewSettlement(t) && !Find.WorldObjects.AnyWorldObjectAt(t)))
            throw new InvalidOperationException("No second settlement tile.");
        var home = SettleUtility.AddNewHome(tile, Faction.OfPlayer);
        secondMap = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(90, 1, 90), home.def);
        ClearSecond();

        foreach (var cell in CellRect.CenteredOn(map.Center, 9))
        {
            if (map.terrainGrid.CanRemoveTopLayerAt(cell)) map.terrainGrid.RemoveTopLayer(cell, false);
            map.terrainGrid.SetFoundation(cell, TerrainDef.Named("Substructure"));
        }
        var engine = (Building_GravEngine)Place("GravEngine", At(0, 0));
        Place("PilotConsole", At(0, 6));
        var holds = new[] { Build(ArchiveName, "Archive", -5), Build(DigitalName, "Digital", 5) };
        var archive = (Building_ColdStorage)holds[0].Store;
        Fill(archive, ArchiveCargo, i => Stack(ThingDefOf.Jade, 1 + i % 50));
        for (int i = 0; i < DigitalCargo; i++) holds[1].Unit.HandleNewItem(Stack(ThingDefOf.Silver, ThingDefOf.Silver.stackLimit));
        int jade = Whole(ThingDefOf.Jade), silver = Whole(ThingDefOf.Silver);
        Record(archive.StoredItemsCount == ArchiveCargo && holds[1].Unit.StoredItemsCount == DigitalCargo,
            $"Before launch: {archive.StoredItemsCount} and {holds[1].Unit.StoredItemsCount} stacks are loaded");

        var ship = Launch(engine, "Launch");
        Record(holds.All(h => !h.Store.Spawned && h.Aboard.All(p => !p.Spawned) && h.Ground.All(p => p.Spawned)),
            "Launch: the storage units and their ports are aboard, the other ports stay");
        Advance(20);
        Record(holds.All(h => h.Ground.All(Far)), "In flight: the ports on the ground say that the storage unit is too far away");
        ship.Rotation = Rot4.East;
        Land(ship, secondMap, "Landing");
        CheckCargo("Landing", secondMap, map);
        CheckAboard("Landing", secondMap);
        CheckLeft("Landing");

        engine.ForceSubstructureDirty();
        ship = Launch(engine, "Second launch");
        ship = SaveInFlight(ship);
        CheckLinks("Loaded in flight");
        Land(ship, map, "Return");
        CheckCargo("Return", map, secondMap);
        CheckAboard("Return", map);
        foreach (var hold in holds)
        {
            Give(hold);
            Record(hold.Ground.All(p => !Far(p)) && On(hold.Ground[0]) > 0, $"Return: the ports of {hold.Name} on the ground work again");
        }
        CheckLinks("Return");

        Freight Build(string name, string label, int x)
        {
            var store = (Building)Place(name, At(x, 3));
            store.PostMapInit();
            Power(store, true);
            int side = Math.Sign(x);
            var hold = new Freight(label, store,
                [Linked(x, -4, StorageIOMode.Output), Linked(x + side * 2, -4, StorageIOMode.Input)],
                [Linked(x + side * 9, 0, StorageIOMode.Output), Linked(x + side * 9, 4, StorageIOMode.Input)]);
            return hold;

            Building_StorageUnitIOBase Linked(int px, int pz, StorageIOMode mode)
            {
                var port = (Building_StorageUnitIOBase)Place("PRF_IOPort_I", At(px, pz));
                port.IOMode = mode;
                port.BoundStorageUnit = (ILinkableStorageParent)store;
                Power(port, true);
                if (mode == StorageIOMode.Output)
                {
                    port.GetStoreSettings().filter.SetDisallowAll();
                    port.GetStoreSettings().filter.SetAllow(ThingDefOf.Gold, true);
                }
                return port;
            }
        }

        int Whole(ThingDef def) => new[] { map, secondMap }.Sum(m => m.listerThings.ThingsOfDef(def).Sum(t => t.stackCount)) +
            Held((Building_ColdStorage)holds[0].Store, def);

        void Give(Freight hold)
        {
            foreach (var port in hold.All) foreach (var gold in GoldAt(port)) gold.Destroy();
            for (int i = 0; i < 3; i++) hold.Unit.HandleNewItem(Stack(ThingDefOf.Gold, ThingDefOf.Gold.stackLimit));
            Advance(60);
        }

        Thing[] GoldAt(Thing port) => port.Spawned ? port.Position.GetThingList(port.Map).Where(t => t.def == ThingDefOf.Gold).ToArray() : [];

        void CheckCargo(string label, Map here, Map gone)
        {
            var units = holds.Select(h => h.Unit).ToArray();
            Record(units[0].StoredItemsCount == ArchiveCargo && Whole(ThingDefOf.Jade) == jade && Held((Building_ColdStorage)holds[0].Store, ThingDefOf.Jade) == jade,
                $"{label}: the archive has its {ArchiveCargo} stacks ({units[0].StoredItemsCount}, {Whole(ThingDefOf.Jade)} of {jade} pieces)");
            var stored = units[1].StoredItems.Where(t => t.def == ThingDefOf.Silver).ToArray();
            Record(stored.Length == DigitalCargo && stored.Distinct().Count() == DigitalCargo && stored.All(t => t.Map == here) &&
                Whole(ThingDefOf.Silver) == silver, $"{label}: the digital unit has its {DigitalCargo} stacks ({stored.Length}, {Whole(ThingDefOf.Silver)} of {silver} pieces)");
            int there = gone.GetComponent<PRFMapComponent>().ColdStorageBuildings.Count(b => b == holds[0].Store);
            int now = here.GetComponent<PRFMapComponent>().ColdStorageBuildings.Count(b => b == holds[0].Store);
            Record(there == 0 && now == 1, $"{label}: the archive is registered once ({there} and {now})");
        }

        void CheckAboard(string label, Map here)
        {
            foreach (var hold in holds)
            {
                Record(hold.Store.Map == here && hold.Aboard.All(p => p.Map == here && !Far(p)) &&
                    hold.Aboard.All(p => p.TryGetComp<CompPowerTrader>().PowerOn), $"{label}: {hold.Name} and its ports aboard are on the map with power");
                Give(hold);
                var uranium = Stack(ThingDefOf.Uranium, 7);
                GenSpawn.Spawn(uranium, hold.Aboard[1].Position, here);
                Advance(20);
                int taken = hold.Unit.StoredItems.Where(t => t.def == ThingDefOf.Uranium).Sum(t => t.stackCount);
                Record(On(hold.Aboard[0]) > 0 && taken == 7, $"{label}: the ports of {hold.Name} aboard give out and take in ({On(hold.Aboard[0])}, {taken})");
                foreach (var item in hold.Unit.StoredItems.Where(t => t.def == ThingDefOf.Uranium || t.def == ThingDefOf.Gold).ToArray()) item.Destroy();
                foreach (var gold in GoldAt(hold.Aboard[0])) gold.Destroy();
            }
            CheckLinks(label);
        }

        void CheckLeft(string label)
        {
            foreach (var hold in holds)
            {
                Give(hold);
                Record(hold.Ground.All(Far) && On(hold.Ground[0]) == 0 && !Attracts(hold.Ground[1]), $"{label}: the ports of {hold.Name} left behind sleep");
                foreach (var item in hold.Unit.StoredItems.Where(t => t.def == ThingDefOf.Gold).ToArray()) item.Destroy();
                foreach (var gold in GoldAt(hold.Aboard[0])) gold.Destroy();
            }
        }

        void CheckLinks(string label)
        {
            int links = holds.Sum(h => h.All.Count(p => p.BoundStorageUnit == h.Store));
            int listed = holds.Sum(h => h.All.Count(p => Registered(h.Store, p) == 1));
            Record(links == 8 && listed == 8, $"{label}: all 8 ports are linked once ({links} links, {listed} in the lists)");
        }

        Gravship Launch(Building_GravEngine from, string label)
        {
            Gravship built = null;
            var watch = Stopwatch.StartNew();
            try { built = GravshipUtility.GenerateGravship(from); }
            catch (Exception e) { Report(e.ToString()); }
            finally { GravshipUtility.generatingGravship = false; }
            Report($"MEASURE|{label}|{watch.Elapsed.TotalMilliseconds:F1} ms");
            Record(built != null, $"{label}: no error");
            return built ?? throw new InvalidOperationException("No ship.");
        }

        void Land(Gravship arriving, Map to, string label)
        {
            // The game picks this place with the landing marker of the player.
            var land = typeof(WorldComponent_GravshipController).GetMethod("PlaceGravship", BindingFlags.Instance | BindingFlags.NonPublic);
            Exception failure = null;
            var watch = Stopwatch.StartNew();
            try { land.Invoke(Find.GravshipController, [arriving, to.Center, to]); }
            catch (TargetInvocationException e) { failure = e.InnerException; Report(failure.ToString()); }
            finally { GravshipPlacementUtility.placingGravship = false; }
            Report($"MEASURE|{label}|{watch.Elapsed.TotalMilliseconds:F1} ms");
            Current.Game.Gravship = null;
            Record(failure == null, $"{label}: no error" + (failure == null ? "" : $" ({failure.GetType().Name})"));
            Advance(20);
        }

        // The ship and the ports on the ground go through one file, as in a save of the colony.
        Gravship SaveInFlight(Gravship flying)
        {
            var ground = holds.SelectMany(h => h.Ground).Cast<Thing>().ToList();
            var places = ground.Select(p => p.Position).ToArray();
            foreach (var port in ground) port.DeSpawn();
            var ids = holds.Select(h => (h.Store.thingIDNumber, h.Aboard.Select(p => p.thingIDNumber).ToArray())).ToArray();
            string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "flight.xml");
            Scribe.saver.InitSaving(file, "flight");
            try { Exchange(ref flying, ref ground); }
            finally { Scribe.saver.FinalizeSaving(); }
            Gravship loaded = null;
            List<Thing> ports = null;
            Scribe.loader.InitLoading(file);
            try { Exchange(ref loaded, ref ports); }
            finally { Scribe.loader.FinalizeLoading(); }
            File.Delete(file);
            var aboard = loaded.Things.ToDictionary(t => t.thingIDNumber);
            engine = loaded.Things.OfType<Building_GravEngine>().Single();
            for (int i = 0; i < holds.Length; i++)
            {
                holds[i] = new Freight(holds[i].Name, (Building)aboard[ids[i].thingIDNumber],
                    ids[i].Item2.Select(id => (Building_StorageUnitIOBase)aboard[id]).ToArray(),
                    ports.Skip(i * 2).Take(2).Cast<Building_StorageUnitIOBase>().ToArray());
            }
            for (int i = 0; i < ports.Count; i++) Move(ports[i], places[i], map);
            Advance(20);
            Record(holds.All(h => h.Ground.All(Far)), "Loaded in flight: the ports on the ground sleep");
            return loaded;
        }

        static void Exchange(ref Gravship flying, ref List<Thing> ground)
        {
            Scribe_Deep.Look(ref flying, "ship");
            Scribe_Collections.Look(ref ground, "ground", LookMode.Deep);
        }
    }
}
