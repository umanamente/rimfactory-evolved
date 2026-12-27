using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ProjectRimFactory.Wagons;

// Everything the route thread needs to know about the map and the wagon.
internal sealed record WagonRouteRequest(RouteGrid Grid, Chassis Car, Body[] Start, Pose[] Goals)
{
    internal DriveLeg? Retreat { get; init; }
    internal WagonWires Wires { get; init; }
    internal WagonReserves Reserves { get; init; }
    internal List<DriveLeg> Run(CancellationToken token)
    {
        var route = Find(Grid, token);
        if (route == null || Wires == null) return route;
        Wires.Connect(route);
        if (Reserves == null) return route;
        bool[] covered = null;
        return WagonForecast.Choose(route, toll =>
        {
            covered ??= Wires.Covered();
            var along = Find(Grid.Along(covered, toll), token);
            if (along != null) Wires.Connect(along);
            return along;
        }, Car, Reserves);
    }
    private List<DriveLeg> Find(RouteGrid grid, CancellationToken token)
    {
        var route = WagonFreeDrive.Plan(grid, Car, Start, Goals, token);
        if (route != null || Retreat == null) return route;
        var back = Retreat.Value;
        var suffix = WagonFreeDrive.Plan(grid, Car, WagonFreeDrive.At(back, Car, back.Step.Length), Goals, token);
        return suffix == null ? null : new[] { back }.Concat(suffix).ToList();
    }
}
