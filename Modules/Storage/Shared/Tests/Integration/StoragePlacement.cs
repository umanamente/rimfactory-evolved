using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

/// <summary>Run on a disposable quick-test map with -rfe-storage-placement.</summary>
public sealed class StoragePlacement : GameComponent
{
    private bool pending;
    private Map map;
    private PRF_Building machine;

    public StoragePlacement(Game game) { }

    public override void StartedNewGame()
    {
        pending = GenCommandLine.CommandLineArgPassed("rfe-storage-placement") &&
                  GenCommandLine.CommandLineArgPassed("quicktest") &&
                  GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) &&
                  !string.IsNullOrWhiteSpace(path);
    }

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        try
        {
            map = Find.CurrentMap;
            Find.TickManager.Pause();
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
            foreach (var cell in CellRect.CenteredOn(map.Center, 24))
            {
                map.roofGrid.SetRoof(cell, null);
                map.fogGrid.Unfog(cell);
                foreach (var thing in cell.GetThingList(map).ToArray())
                    if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        thing.DeSpawn();
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
            }

            machine = Build<PRF_Building>("PRF_SimplePuller_I", At(-8, -6));
            foreach (var (name, x) in new[]
            {
                ("PRF_WoodCrate_I", -6), ("PRF_WoodCrate_II", 0), ("PRF_DigitalStorageUnit_I", 6)
            })
                CheckMassStorage(Build<Building_MassStorageUnit>(name, At(x, 0)));
            CheckOrdinaryStockpile();
            Report("PASS");
        }
        catch (Exception error)
        {
            Report("FAIL " + error);
        }
        UnityEngine.Application.Quit();
    }

    private IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);

    private T Build<T>(string name, IntVec3 cell) where T : Building
    {
        var def = ThingDef.Named(name);
        var building = (T)ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        building.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(building, cell, map, Rot4.North);
        if (building is Building_MassStorageUnitPowered powered) powered.PostMapInit();
        if (building.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        if (building is Building_Storage storage)
            storage.GetStoreSettings().filter.SetAllowAll(null);
        return building;
    }

    private static Thing Stack(ThingDef def, int count)
    {
        var item = ThingMaker.MakeThing(def);
        item.stackCount = count;
        return item;
    }

    private static Thing[] Contents(Building_MassStorageUnit storage) =>
        storage.AllSlotCells().SelectMany(cell => cell.GetThingList(storage.Map))
            .Where(item => item.def.category == ThingCategory.Item).Distinct().ToArray();

    private static void Clear(Building_MassStorageUnit storage)
    {
        foreach (var item in Contents(storage)) item.Destroy();
        storage.RefreshStorage(true);
    }

    private void CheckMassStorage(Building_MassStorageUnit storage)
    {
        var cells = storage.AllSlotCells().ToArray();
        foreach (bool entire in new[] { false, true })
        foreach (var cell in cells)
        {
            Clear(storage);
            var seed = Stack(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit);
            GenSpawn.Spawn(seed, storage.Position, map);
            storage.RefreshStorage(true);
            machine.OutputToEntireStockpile = entire;
            var incoming = Stack(ThingDefOf.WoodLog, 15);
            bool accepted = machine.PRFTryPlaceThing(incoming, cell, map);
            var contents = Contents(storage);
            Check(accepted && contents.Contains(incoming) && contents.Length == 2 &&
                  seed.Spawned && seed.stackCount == ThingDefOf.Steel.stackLimit &&
                  incoming.stackCount == 15 && storage.StoredItems.Contains(incoming),
                $"{storage.def.defName} entire={entire} target={cell - storage.Position}: two intact stacks accepted");
        }

        Clear(storage);
        machine.OutputToEntireStockpile = true;
        int limit = storage.ModExtensionCrate.limit;
        for (int i = 0; i < limit; i++)
        {
            var item = Stack(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit);
            if (!machine.PRFTryPlaceThing(item, cells.First(c => c != storage.Position), map))
                throw new InvalidOperationException($"{storage.def.defName}: filling slot {i + 1}/{limit} failed");
        }

        foreach (bool entire in new[] { false, true })
        foreach (var cell in cells)
        {
            machine.OutputToEntireStockpile = entire;
            var extra = Stack(ThingDefOf.WoodLog, 15);
            bool accepted = machine.PRFTryPlaceThing(extra, cell, map);
            Check(!accepted && !extra.Spawned && !extra.Destroyed && extra.stackCount == 15 &&
                  Contents(storage).Length == limit && storage.StoredItems.Count == limit,
                $"{storage.def.defName} entire={entire} target={cell - storage.Position}: full storage refused intact incoming stack");
            extra.Destroy();
        }

        if (storage is ProjectRimFactory.Storage.Building_Crate)
        {
            var partial = Contents(storage).First(item => item.Position == storage.Position);
            partial.stackCount--;
            var remainder = Stack(ThingDefOf.Steel, 10);
            var source = At(0, 6);
            GenSpawn.Spawn(remainder, source, map);
            machine.OutputToEntireStockpile = false;
            Check(!machine.PRFTryPlaceThing(remainder, storage.Position, map) &&
                  partial.stackCount == ThingDefOf.Steel.stackLimit &&
                  remainder.Spawned && remainder.Position == source && remainder.stackCount == 9 &&
                  Contents(storage).Length == limit, $"{storage.def.defName}: partial placement restores the remainder at its source");
            remainder.Destroy();
        }

        Clear(storage);
        storage.GetStoreSettings().filter.SetAllow(ThingDefOf.WoodLog, false);
        foreach (bool entire in new[] { false, true })
        {
            machine.OutputToEntireStockpile = entire;
            var rejected = Stack(ThingDefOf.WoodLog, 15);
            Check(!machine.PRFTryPlaceThing(rejected, storage.Position, map) &&
                  !rejected.Spawned && !rejected.Destroyed && rejected.stackCount == 15 &&
                  Contents(storage).Length == 0, $"{storage.def.defName} entire={entire}: disallowed material refused");
            rejected.Destroy();
        }
    }

    private void CheckOrdinaryStockpile()
    {
        var first = At(0, -6);
        var second = At(1, -6);
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        zone.AddCell(first);
        zone.AddCell(second);
        zone.GetStoreSettings().filter.SetAllowAll(null);
        GenSpawn.Spawn(Stack(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit), first, map);
        var item = Stack(ThingDefOf.WoodLog, 15);

        machine.OutputToEntireStockpile = false;
        Check(!machine.PRFTryPlaceThing(item, first, map) && !item.Spawned && !item.Destroyed &&
              item.stackCount == 15 && second.GetItemCount(map) == 0, "Single-cell output respects ordinary stockpile target");
        machine.OutputToEntireStockpile = true;
        Check(machine.PRFTryPlaceThing(item, first, map) && item.Spawned && item.Position == second &&
              item.stackCount == 15, "Entire-stockpile output uses another ordinary stockpile cell");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        Report(description);
    }

    private static void Report(string line) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), line + Environment.NewLine);
}
