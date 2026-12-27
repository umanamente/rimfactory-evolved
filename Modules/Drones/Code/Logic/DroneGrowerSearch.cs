using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones;

// Per-consumer state must outlive Wait jobs, but never reset another drone's sweep.
internal sealed class DroneGrowerRequest(DroneGrowerSearch search)
{
    private DroneGrowerOrder order;
    private int revision = -1;
    private int prepaidTick = -1;
    private bool prepaidSowing;

    internal void Cancel()
    {
        search.Queue.CancelValidation(this);
        prepaidTick = -1;
        order = default;
    }

    internal SearchProgress Request(bool sowing)
    {
        int current = search.Prepare();
        if (current != revision)
        {
            Cancel();
            revision = current;
        }
        return order.Completed(sowing) ? SearchProgress.Exhausted : order.Observe(sowing, search.Request(sowing));
    }

    internal void FinishAttempt(bool? pausedAt)
    {
        if (pausedAt is bool sowing) Request(sowing);
        else Cancel();
    }

    internal bool PrepayValidation(bool sowing)
    {
        int tick = Find.TickManager.TicksGame;
        if (!search.Queue.TryValidate(this, tick)) return false;
        if (!search.CheckLaunch(sowing, tick)) return false;
        prepaidTick = tick;
        prepaidSowing = sowing;
        return true;
    }

    internal bool TryTake(Pawn pawn, bool sowing, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        int tick = Find.TickManager.TicksGame;
        if (!search.Pass(sowing).HasTargets) return false;
        if ((prepaidTick != tick || prepaidSowing != sowing) && !search.Queue.TryValidate(this, tick)) return false;
        prepaidTick = -1;
        return search.TryTake(pawn.Position, sowing, tick, out cell);
    }
}

internal sealed class DroneGrowerSearch
{
    private static readonly ConditionalWeakTable<Area, Revision> areas = new();
    private sealed class Revision { internal int Value; }

    private readonly Building_WorkGiverDroneStation station;
    private readonly Map map;
    private readonly PauseGrid<Zone_Growing> farms;
    internal readonly TickWorkQueue Queue;
    private readonly DroneFieldPass harvest, sow;
    private readonly Func<int, bool> advanceHarvest, advanceSow, skipUnfarmed;
    private readonly Func<int, bool> noHarvest, noSow;
    private readonly Func<int, int, int> skipOutside;
    private readonly Func<int, int, bool> inspectHarvest, inspectSow;
    private readonly Func<int, (int X, int Z)> position;
    private (int Coverage, int Farm, int Allowed, int AreaId) revision;
    private bool hasRevision;
    private int generation;
    private int lastRelease = -1;

    // A scheduling hint only. Vanilla still reserves the actual job and
    // validates every primary and secondary target against other workers.
    private readonly Dictionary<IntVec3, (Pawn_Drone Owner, int JobId, bool Harvest)> claims = new();

    internal DroneGrowerSearch(Building_WorkGiverDroneStation station)
    {
        this.station = station;
        map = station.Map;
        farms = map.GetComponent<PRFMapComponent>().DroneFarms;
        Queue = Current.Game.GetComponent<PRFGameComponent>().DeferredSearch;
        harvest = new DroneFieldPass(station.CreateFieldIndex());
        sow = new DroneFieldPass(station.CreateFieldIndex());
        advanceHarvest = limit => Advance(false, limit);
        advanceSow = limit => Advance(true, limit);
        skipUnfarmed = SkipUnfarmed;
        skipOutside = SkipOutside;
        noHarvest = index => Empty(index, false);
        noSow = index => Empty(index, true);
        inspectHarvest = (x, z) => Inspect(x, z, false);
        inspectSow = (x, z) => Inspect(x, z, true);
        position = Position;
    }

    internal static void NotifyChanged(Map map)
    {
        map?.GetComponent<PRFMapComponent>()?.DroneFarms.Invalidate();
    }

    internal static void NotifyChanged(Area area)
    {
        if (area is Area_Allowed) areas.GetOrCreateValue(area).Value++;
    }

    internal static int AreaRevision(Area area) => area == null ? 0 : areas.GetOrCreateValue(area).Value;

    internal DroneFieldPass Pass(bool sowing) => sowing ? sow : harvest;

    internal int Prepare()
    {
        var area = station.DroneAllowedArea;
        var current = (station.CoverageVersion, farms.Revision,
            AreaRevision(area), area?.ID ?? -1);
        if (!hasRevision || revision != current)
        {
            ResetPasses();
            revision = current;
            hasRevision = true;
        }
        int tick = Find.TickManager.TicksGame;
        if (lastRelease != tick)
        {
            lastRelease = tick;
            // Removal during dictionary enumeration is supported by .NET 10.
            // Job ids also cover pooled jobs, interruptions and a failed start.
            foreach (var (cell, claim) in claims)
            {
                if (claim.Owner.Spawned && claim.Owner.CurJob?.loadID == claim.JobId) continue;
                claims.Remove(cell);
                if (claim.Harvest) harvest.Changed(cell.x, cell.z);
                for (int i = 0; i < 9; i++)
                {
                    var c = cell + GenRadial.ManualRadialPattern[i];
                    if (InArea(c)) sow.Changed(c.x, c.z);
                }
            }
        }
        return generation;
    }

    private void ResetPasses()
    {
        Queue.Cancel(advanceHarvest);
        Queue.Cancel(advanceSow);
        harvest.Clear();
        sow.Clear();
        hasRevision = false;
        generation++;
    }

    internal void Cancel()
    {
        ResetPasses();
        claims.Clear();
    }

    internal void Assigned(Pawn_Drone owner, Job job, IntVec3 offered)
    {
        int tick = Find.TickManager.TicksGame;
        bool harvesting = job.def == JobDefOf.Harvest;
        Track(offered);
        if (harvesting && job.targetQueueA != null)
            foreach (var target in job.targetQueueA) Track(target.Cell);
        else if (job.targetA.IsValid && job.targetA.Cell != offered) Track(job.targetA.Cell);

        void Track(IntVec3 cell)
        {
            if (!InArea(cell)) return;
            harvest.Remove(cell.x, cell.z, tick);
            sow.Remove(cell.x, cell.z, tick);
            claims[cell] = (owner, job.loadID, harvesting);
        }
    }

    internal SearchProgress Request(bool sowing)
    {
        var pass = Pass(sowing);
        var status = pass.Request(Find.TickManager.TicksGame, !sowing && sow.HasTargets);
        if (pass.NeedsWork) Queue.Enqueue(sowing ? advanceSow : advanceHarvest);
        return status;
    }

    internal bool CheckLaunch(bool sowing, int tick)
    {
        var pass = Pass(sowing);
        var pos = station.Position;
        if (!pass.TrySelect(pos.x, pos.z, out var selected)) return false;
        var c = new IntVec3(selected.X, 0, selected.Z);
        // A cached crop may have disappeared, or been claimed by another
        // station, between discovery and admission to the launch queue.
        if (Inspect(c.x, c.z, sowing) && (sowing || !station.Map.reservationManager
            .IsReservedByAnyoneOf(c.GetPlant(station.Map), station.Faction))) return true;
        pass.Remove(c.x, c.z, tick);
        Request(sowing);
        return false;
    }

    internal bool TryTake(IntVec3 origin, bool sowing, int tick, out IntVec3 cell)
    {
        var pass = Pass(sowing);
        cell = IntVec3.Invalid;
        if (!pass.TrySelect(origin.x, origin.z, out var selected)) return false;
        cell = new IntVec3(selected.X, 0, selected.Z);
        pass.Remove(cell.x, cell.z, tick);
        return true;
    }

    // A performance threshold only. Neither scan relies on a fixed radius.
    private const int WideThreshold = 1024;
    internal bool LargeArea => station.DroneAllowedArea is { } area
        ? area.TrueCount >= WideThreshold : map.cellIndices.NumGridCells >= WideThreshold;

    private bool Advance(bool sowing, int limit)
    {
        if (!station.CanSearchForJobs || !station.GrowingEnabled || station.IsSleeping)
        {
            Cancel();
            return false;
        }
        Prepare();
        bool local = station.DroneAllowedArea is DroneArea;
        int count = local ? station.GrowingCoverage.Count + 1 : station.Map.cellIndices.NumGridCells;
        bool wide = !local || count > WideThreshold;
        return Pass(sowing).Advance(Find.TickManager.TicksGame, count, limit, position,
            sowing ? inspectSow : inspectHarvest, local ? null : skipUnfarmed,
            !wide && farms.Ready == null ? null : sowing ? noSow : noHarvest, wide,
            !local && station.DroneAllowedArea != null ? skipOutside : null);
    }

    private bool Empty(int index, bool sowing)
    {
        // The cache covers the map, independent of the current station radius
        // and allowed area. Hydroponics and actual plant state stay live.
        if (station.DroneAllowedArea is DroneArea)
        {
            var cells = station.GrowingCoverage;
            index = map.cellIndices.CellToIndex(index < cells.Count ? cells[index] : station.Position);
        }
        var zone = farms.Ready is { } zones ? zones[index]
            : map.zoneManager.ZoneAt(map.cellIndices.IndexToCell(index)) as Zone_Growing;
        if (zone == null || sowing)
            return (zone == null || !zone.allowSow) && map.edificeGrid[index] is not Building_PlantGrower;
        var things = map.thingGrid.ThingsListAtFast(index);
        return things.Count == 0 || things[0] is Plant plant && !plant.HarvestableNow;
    }

    private int SkipOutside(int start, int end)
    {
        var allowed = station.DroneAllowedArea.InnerGrid;
        while (start < end && !allowed[start]) start++;
        return start;
    }

    private bool SkipUnfarmed(int index)
    {
        if (station.DroneAllowedArea is { } area && !area[index]) return true;
        if (farms.Ready is { } zones)
            return zones[index] == null && map.edificeGrid[index] is not Building_PlantGrower;
        IntVec3 cell = map.cellIndices.IndexToCell(index);
        return cell.GetZone(map) is not Zone_Growing && cell.GetEdifice(map) is not Building_PlantGrower;
    }

    private (int X, int Z) Position(int index)
    {
        var local = station.DroneAllowedArea is DroneArea ? station.GrowingCoverage : null;
        var c = local == null ? station.Map.cellIndices.IndexToCell(index)
            : index < local.Count ? local[index] : station.Position;
        return (c.x, c.z);
    }

    private bool InArea(IntVec3 c) => c.InBounds(station.Map) && (station.DroneAllowedArea == null || station.DroneAllowedArea[c]);

    private bool Inspect(int x, int z, bool sowing)
    {
        var c = new IntVec3(x, 0, z);
        return InArea(c) && !claims.ContainsKey(c) && MightHaveWork(station.Map, c, sowing);
    }

    private static bool MightHaveWork(Map map, IntVec3 cell, bool sowing)
    {
        var zone = cell.GetZone(map) as Zone_Growing;
        var grower = cell.GetEdifice(map) as Building_PlantGrower;
        if (zone == null && grower == null) return false;
        var plant = cell.GetPlant(map);
        if (!sowing)
        {
            return plant != null && plant.HarvestableNow && plant.LifeStage == PlantLifeStage.Mature
                && plant.def.plant.autoHarvestable;
        }
        if (zone is { allowSow: false } && grower == null) return false;
        if (grower != null && !grower.CanAcceptSowNow() && zone is not { allowSow: true }) return false;
        // The anchor initializes the same settable as vanilla's grower scanner.
        var wanted = WorkGiver_Grower.CalculateWantedPlantDef(grower?.Position ?? zone.Position, map);
        if (wanted == null || plant?.def == wanted || cell.GetVacuum(map) >= 0.5f
            || !PlantUtility.GrowthSeasonNow(cell, map, wanted)) return false;

        // Sow may first cut a tree on this cell, cut a neighbour or move an
        // item. Keep these jobs even when planting here is currently impossible.
        if (plant?.def.plant.blockAdjacentSow == true) return true;
        if (PlantUtility.AdjacentSowBlocker(wanted, cell, map) is Plant neighbour)
        {
            // The sow worker will never clear a correctly planted neighbour.
            return neighbour.Position.GetPlantToGrowSettable(map)?.GetPlantDefToGrow() != neighbour.def;
        }
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing.def.BlocksPlanting()) return thing is Plant || thing.def.EverHaulable;
        }
        return wanted.CanNowPlantAt(cell, map);
    }
}
