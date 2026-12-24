using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Drones;

/// <summary>
/// Named station groups are local to a map. Group membership is saved by the
/// station and does not change its lockdown or power state.
/// </summary>
public sealed class DroneStationGroups : MapComponent
{
    private List<string> names = [];
    internal IReadOnlyList<string> Names => names;

    public DroneStationGroups(Map map) : base(map) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref names, "rfeDroneStationGroups", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            names = (names ?? []).Select(Normalize).Where(name => name != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    internal static string Normalize(string name)
    {
        var result = name?.Trim();
        return string.IsNullOrEmpty(result) || result.Length > 30 ? null : result;
    }

    internal string Find(string requested) => names.FirstOrDefault(name =>
        string.Equals(name, requested, StringComparison.OrdinalIgnoreCase));

    internal bool TryCreate(string requested, out string name)
    {
        name = Normalize(requested);
        if (name == null || Find(name) != null) return false;
        names.Add(name);
        return true;
    }

    /// <summary>
    /// Return the current player stations and reconcile membership after a
    /// load or when a station is rebuilt on another map.
    /// </summary>
    internal List<Building_DroneStation> Stations()
    {
        var stations = map.listerBuildings.AllBuildingsColonistOfClass<Building_DroneStation>()
            .Where(IsOwned).OrderBy(station => station.thingIDNumber).ToList();
        foreach (var station in stations)
        {
            var group = Normalize(station.DroneGroup);
            if (group == null)
            {
                station.DroneGroup = null;
                continue;
            }

            var canonical = Find(group);
            if (canonical == null)
            {
                names.Add(group);
                canonical = group;
            }
            station.DroneGroup = canonical;
        }
        return stations;
    }

    internal bool IsOwned(Building_DroneStation station) =>
        station != null && station.Spawned && station.Map == map && station.Faction == Faction.OfPlayer;

    internal void Assign(IEnumerable<Building_DroneStation> stations, string name)
    {
        string group = name == null ? null : Find(name);
        if (name != null && group == null) return;

        foreach (var station in stations)
            if (IsOwned(station))
                station.DroneGroup = group;
    }

    internal void SetLockdown(IEnumerable<Building_DroneStation> stations, bool lockdown)
    {
        foreach (var station in stations)
            if (IsOwned(station))
                station.SetDroneLockdown(lockdown);
    }
}
