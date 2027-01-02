using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Run in a disposable profile with Save Our Ship 2, Vehicle Framework,
// -headless -quicktest -rfe-ship-storage and an explicit -savedatafolder.
public sealed class ShipStorage : GameComponent
{
    private bool pending;

    public ShipStorage(Game game) { }

    public override void StartedNewGame()
    {
        pending = GenCommandLine.CommandLineArgPassed("rfe-ship-storage")
            && GenCommandLine.CommandLineArgPassed("quicktest")
            && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path)
            && !string.IsNullOrWhiteSpace(path);
    }

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        try
        {
            Find.TickManager.Pause();
            DebugSettings.unlimitedPower = true;
            Transfer(Find.CurrentMap);
            Report("PASS");
        }
        catch (Exception ex) { Report("FAIL " + ex); }
        UnityEngine.Application.Quit();
    }

    private static void Report(string text) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), text + Environment.NewLine);

    private static Building Place(Map map, IntVec3 cell, string name)
    {
        var def = ThingDef.Named(name);
        var building = (Building)ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        building.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(building, cell, map, Rot4.North);
        return building;
    }

    internal static void Transfer(Map ground)
    {
        // Keep the optional ship mod out of the normal test build.
        var sos = AccessTools.TypeByName("SaveOurShip2.ShipInteriorMod2")
            ?? throw new InvalidOperationException("Save Our Ship 2 is required.");
        var ships = ground.components.Single(c => c.GetType().FullName == "SaveOurShip2.ShipMapComp");
        AccessTools.Field(ships.GetType(), "CacheOff").SetValue(ships, true);
        var deck = CellRect.CenteredOn(ground.Center, 8);
        foreach (var cell in deck)
        {
            ground.roofGrid.SetRoof(cell, null);
            ground.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(ground).ToArray())
                if (thing.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Pawn)
                    thing.DeSpawn();
            ground.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
            Place(ground, cell, !deck.ContractedBy(1).Contains(cell) ? "Ship_Beam_Unpowered" : "ShipHullTile");
        }
        foreach (var cell in deck)
            foreach (var item in cell.GetThingList(ground).Where(t => t.def.category == ThingCategory.Item).ToArray())
                item.DeSpawn();

        var core = Place(ground, ground.Center, "Ship_DroneCore");
        var archive = (Building_ColdStorage)Place(ground, ground.Center + new IntVec3(-5, 0, 0), "PRF_ColdStorageUnit_I");
        archive.PostMapInit();
        var gold = ThingMaker.MakeThing(ThingDefOf.Gold);
        gold.stackCount = 17;
        archive.HandleNewItem(gold);
        var origin = ground.GetComponent<PRFMapComponent>().ColdStorageBuildings;
        if (!origin.Contains(archive) || gold.ParentHolder != archive)
            throw new InvalidOperationException("Archive missing before launch.");

        var digital = Load(ground, "PRF_DigitalStorageUnit_I", -4);
        var crate = Load(ground, "PRF_SteelCrate_II", 4);

        AccessTools.Method(ships.GetType(), "RecacheFromRoots").Invoke(ships, null);
        var orbit = (Map)AccessTools.Method(sos, "GeneratePlayerShipMap").Invoke(null, [ground.Size]);
        orbit.fogGrid.ClearAllFog();
        AccessTools.Method(sos, "MoveShip").Invoke(null, [core, orbit, orbit.Center - ground.Center, null, (byte)0, false, false]);
        if (orbit == ground || !Find.Maps.Contains(ground) || core.Map != orbit)
            throw new InvalidOperationException("Expected two distinct maps after launch.");

        int oldEntries = origin.Count(b => b == archive);
        int newEntries = orbit.GetComponent<PRFMapComponent>().ColdStorageBuildings.Count(b => b == archive);
        Report($"{archive.ThingID} origin={oldEntries}, orbit={newEntries}, {gold.ThingID} x{gold.stackCount}");
        CheckCargo(digital, orbit);
        CheckCargo(crate, orbit);
        if (oldEntries != 0 || newEntries != 1 || archive.Map != orbit || gold.MapHeld != orbit ||
            gold.ParentHolder != archive || gold.stackCount != 17 || !archive.StoredItems.Contains(gold))
            throw new InvalidOperationException("Only the destination map should count the archive and its cargo.");
    }

    private static (Building_MassStorageUnit Store, Thing[] Items) Load(Map map, string name, int z)
    {
        var store = (Building_MassStorageUnit)Place(map, map.Center + new IntVec3(4, 0, z), name);
        if (store.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        store.PostMapInit();
        var items = new[] { ThingMaker.MakeThing(ThingDefOf.Gold), ThingMaker.MakeThing(ThingDefOf.Silver),
            ThingMaker.MakeThing(ThingDef.Named("Jade")) };
        for (int i = 0; i < items.Length; i++)
        {
            items[i].stackCount = 11 + i;
            store.HandleNewItem(items[i]);
        }
        CheckCargo((store, items), map);
        return (store, items);
    }

    private static void CheckCargo((Building_MassStorageUnit Store, Thing[] Items) cargo, Map map)
    {
        var (store, items) = cargo;
        Report($"{store.ThingID} map={map.uniqueID} indexed={store.StoredItems.Count}/{items.Length}");
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            if (item.Map != map || item.Position.GetSlotGroup(map)?.parent != store || item.stackCount != 11 + i ||
                store.StoredItems.Count(t => t == item) != 1 || !store.ItemIsLimit(item.def, false, 11 + i) ||
                store.ItemIsLimit(item.def, false, 12 + i))
                throw new InvalidOperationException($"Incorrect stock for {item.ThingID} in {store.ThingID}.");
        }
    }
}
