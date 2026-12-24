using System.Collections.Generic;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// Empties the storage units of a map in small portions. The portions are counted in stacks and cells and not in
/// milliseconds, so that a game runs the same way every time.
/// </summary>
internal sealed partial class StorageClearings(Map map)
{
    internal const int StacksPerTick = 4, DestroyedPerTick = 40, CellsPerTick = 250, RetryTicks = 600;

    private readonly List<StorageClearing> storages = [];
    private List<ClearingPile> piles = [];
    private int turn;

    internal IReadOnlyList<StorageClearing> Storages => storages;
    internal IReadOnlyList<ClearingPile> Piles => piles;

    internal static StorageClearings On(Map map) => map?.GetComponent<PRFMapComponent>()?.Clearings;

    internal void Register(StorageClearing storage)
    {
        if (!storages.Contains(storage)) storages.Add(storage);
    }

    internal void Deregister(StorageClearing storage)
    {
        storage.Cells = null;
        storages.Remove(storage);
    }

    /// <summary>Keeps the contents of a storage unit that has just gone.</summary>
    internal void Keep(CellRect source, ThingOwner<Thing> contents)
    {
        if (contents.Count > 0) piles.Add(new ClearingPile(map, source, contents));
    }

    internal void Tick()
    {
        int jobs = storages.Count + piles.Count;
        if (jobs == 0) return;
        for (int i = 0; i < storages.Count; i++) storages[i].Follow();

        int stacks = StacksPerTick, cells = CellsPerTick, destroyed = DestroyedPerTick;
        // All of them share the portion. Each tick begins with another one.
        turn = (turn + 1) % jobs;
        for (int i = 0; i < jobs && (stacks > 0 || destroyed > 0); i++)
        {
            int job = (turn + i) % jobs;
            if (job >= storages.Count)
            {
                var pile = piles[job - storages.Count];
                Place(pile.Items.InnerListForReading, pile.Source, ref pile.Cells, ref pile.RetryAt, ref stacks, ref cells);
                continue;
            }
            var storage = storages[job];
            if (storage.Mode == ClearingMode.Unload && storage.Holds)
                storage.Blocked = !Place(storage.Storage.StoredItems, storage.Building.OccupiedRect(),
                    ref storage.Cells, ref storage.RetryAt, ref stacks, ref cells);
            else if (storage.Mode == ClearingMode.Destroy && storage.Ordered)
                for (var items = storage.Storage.StoredItems; items.Count > 0 && destroyed > 0; destroyed--)
                {
                    var item = items[^1];
                    item.Destroy();
                    if (items.Count == 0 || items[^1] != item) continue;
                    // The game or another mod refuses to destroy it. Ask the player again.
                    storage.Choose(ClearingMode.Wait);
                    break;
                }
        }
        for (int i = piles.Count - 1; i >= 0; i--)
            if (piles[i].Items.Count == 0) piles.RemoveAt(i);
    }

    /// <returns>False if there is no room for the rest.</returns>
    private bool Place(List<Thing> items, CellRect source, ref ClearingCells cells, ref int retryAt, ref int stacks, ref int steps)
    {
        int now = Find.TickManager.TicksGame;
        if (items.Count == 0) return true;
        if (now < retryAt) return false;
        cells ??= new ClearingCells(map, source);
        // The last stacks are the cheapest to take out. One that is in use stays for later.
        for (int i = items.Count - 1, looked = 0; i >= 0 && stacks > 0 && looked < 64; i--, looked++)
        {
            if (i >= items.Count) continue;
            var item = items[i];
            if (StockReservations.Busy(map, item)) continue;
            if (cells.Unused == 0 && !cells.Exhausted)
            {
                cells.Advance(steps);
                steps = 0;
            }
            if (!cells.TryTake(item, out var cell))
            {
                if (!cells.Exhausted) return true;
                cells = null;
                retryAt = now + RetryTicks;
                return false;
            }
            if (item.Spawned) item.DeSpawn();
            else item.holdingOwner?.Remove(item);
            GenSpawn.Spawn(item, cell, map);
            item.SetForbidden(false, false);
            stacks--;
        }
        // Prepare the next ones while there is time.
        if (!cells.Enough(StacksPerTick * 60))
        {
            cells.Advance(steps);
            steps = 0;
        }
        return true;
    }

    internal void ExposeData()
    {
        Scribe_Collections.Look(ref piles, "rfeClearingPiles", LookMode.Deep, map);
        piles ??= [];
        if (Scribe.mode == LoadSaveMode.PostLoadInit) piles.RemoveAll(pile => pile?.Items == null);
    }
}
