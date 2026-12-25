using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// Finds free cells around a storage unit, the nearest first. A colonist has to be able to walk from the storage
/// to each of them. The search does a small part of the work at a time and keeps its place.
/// </summary>
internal sealed class ClearingCells
{
    private readonly Map map;
    private readonly IntVec3 center;
    private readonly bool[] seen;
    private readonly PriorityQueue<IntVec3, int> open = new();
    private readonly HashSet<IntVec3> reserved = [];
    private readonly List<IntVec3> found = [];
    // How many of the cells up to this one lie under a roof.
    private readonly List<int> roofed = [];
    private readonly List<int> reach = [];
    private int next;

    internal ClearingCells(Map map, CellRect source)
    {
        this.map = map;
        center = source.CenterCell;
        seen = new bool[map.cellIndices.NumGridCells];
        foreach (var building in map.listerBuildings.allBuildingsColonist)
            if (!source.Contains(building.Position)) Reserve(building);
        foreach (var cell in source)
            if (cell.InBounds(map)) seen[map.cellIndices.CellToIndex(cell)] = true;
        foreach (var cell in source) Visit(cell);
    }

    internal IReadOnlyList<IntVec3> Found => found;
    internal IntVec3 Center => center;
    internal bool Exhausted => open.Count == 0;
    internal int Unused => found.Count - next;

    internal bool Enough(int count) => Exhausted || Unused >= count;

    /// <summary>The radius, the cells under a roof and the stacks without room, for the next stacks.</summary>
    internal (int Cells, int Radius, int Roofed, int Outdoors, int NoRoom) Summary(int count)
    {
        int cells = Mathf.Min(count, Unused), last = next + cells - 1;
        if (cells <= 0) return (0, 0, 0, 0, count);
        int dry = roofed[last] - (next > 0 ? roofed[next - 1] : 0);
        return (cells, Mathf.CeilToInt(Mathf.Sqrt(reach[last])), dry, cells - dry, Exhausted ? count - cells : 0);
    }

    internal void Advance(int steps)
    {
        for (; steps > 0 && open.TryDequeue(out var cell, out int distance); steps--)
        {
            if (Allows(cell))
            {
                found.Add(cell);
                roofed.Add((roofed.Count > 0 ? roofed[^1] : 0) + (cell.Roofed(map) ? 1 : 0));
                reach.Add(Mathf.Max(reach.Count > 0 ? reach[^1] : 0, distance));
            }
            Visit(cell);
        }
    }

    /// <summary>The next cell that is still free. Something may have changed since the search.</summary>
    internal bool TryTake(Thing item, out IntVec3 cell)
    {
        while (next < found.Count)
        {
            cell = found[next++];
            if (Allows(cell) && GenSpawn.CanSpawnAt(item.def, cell, map)) return true;
        }
        cell = IntVec3.Invalid;
        return false;
    }

    private void Visit(IntVec3 from)
    {
        foreach (var step in GenAdj.CardinalDirections)
        {
            var cell = from + step;
            if (!cell.InBounds(map)) continue;
            int index = map.cellIndices.CellToIndex(cell);
            if (seen[index]) continue;
            seen[index] = true;
            if (cell.Fogged(map) || !cell.Walkable(map)) continue;
            open.Enqueue(cell, cell.DistanceToSquared(center));
        }
    }

    private bool Allows(IntVec3 cell)
    {
        if (reserved.Contains(cell) || !cell.Standable(map) || cell.Fogged(map)) return false;
        var terrain = cell.GetTerrain(map);
        if (terrain.IsWater || terrain.dangerous) return false;
        // Any zone has a purpose, and so has any storage.
        if (map.zoneManager.ZoneAt(cell) != null || cell.GetSlotGroup(map) != null) return false;
        var things = cell.GetThingList(map);
        for (int i = 0; i < things.Count; i++)
        {
            var def = things[i].def;
            if (def.category == ThingCategory.Item || def.IsBlueprint || def.IsFrame || def.preventDroppingThingsOn) return false;
            if (def.category == ThingCategory.Building && def.building?.isPowerConduit != true) return false;
        }
        return true;
    }

    // A stack on these cells would stop a machine, or a machine would take it away.
    private void Reserve(Building building)
    {
        if (building.def.HasSingleOrMultipleInteractionCells)
            foreach (var cell in building.InteractionCells) reserved.Add(cell);
        if (building is Building_ItemPuller arm) reserved.Add(arm.InputCell);
        switch (building)
        {
            case IProductOutput machine: reserved.Add(machine.OutputCell()); break;
            case PRF_Building machine: reserved.Add(machine.OutputCell()); break;
            case PRF_BuildingBill machine: reserved.Add(machine.OutputCell()); break;
        }
        if (building.GetComp<CompOutputAdjustable>() is { } output) reserved.Add(output.CurrentCell);
        var inputs = building switch
        {
            Building_DynamicBillGiver assembler => assembler.IngredientStackCells,
            Building_SmartHopper hopper => hopper.CellsToTarget,
            Building_AutoMachineTool or Building_FuelingMachine => building.InputCells(),
            _ => []
        };
        foreach (var cell in inputs) reserved.Add(cell);
    }
}
