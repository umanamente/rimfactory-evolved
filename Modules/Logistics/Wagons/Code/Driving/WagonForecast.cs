using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Wagons;

/// <summary>What a wagon had when its route was requested. Read on the route thread.</summary>
internal sealed record WagonReserves(float Charge, float Fuel, float Capacity, int Range, float Speed, bool Plugged);

/// <summary>Whether the energy is enough for a route, the leg before which the wagon has to charge first, and the seconds it stands.</summary>
internal readonly record struct Outlook(bool Possible, int FirstStop, double Wait)
{
    internal bool Fits => Possible && FirstStop < 0;
}

// The energy along a route, in the units of the tank. The route thread chooses a route with it, and the wagon on the road
// learns from it where to charge before it leaves the last conduit.
internal sealed class WagonForecast
{
    // A little more than the trip needs, because the charge comes once per second.
    internal const float Margin = .2f;
    // A route along conduits may be this many times as expensive as the shortest one.
    internal const float LongestDetour = 2;
    // How much further a cell without a conduit seems to be.
    private static readonly float[] Tolls = [3, 10];

    private readonly float[] cost, gain, watts, need, enough;
    internal int Legs => cost.Length;
    internal float Cost { get; }

    internal WagonForecast(IReadOnlyList<DriveLeg> route, DriveSchedule schedule, int range)
    {
        int n = route.Count;
        cost = new float[n];
        gain = new float[n];
        watts = new float[n];
        need = new float[n];
        enough = new float[n];
        for (int i = 0; i < n; i++)
        {
            cost[i] = route[i].Cost / range;
            watts[i] = route[i].Watts;
            gain[i] = PerSecond(watts[i]) * (float)(schedule.End(i) - schedule.Start(i));
        }
        for (int i = n - 1; i >= 0; i--)
        {
            // Beside a conduit the wagon can stop before every leg. Elsewhere it has to reach the next conduit or the end.
            need[i] = cost[i] + (watts[i] <= 0 && i + 1 < n && watts[i + 1] <= 0 ? need[i + 1] : 0);
            enough[i] = Math.Max(need[i], cost[i] - gain[i] + (i + 1 < n ? enough[i + 1] : 0));
        }
        Cost = cost.Sum();
    }

    private static float PerSecond(float watts) => WagonPower.Gain(watts, 60);

    /// <summary>The least energy to start this leg with.</summary>
    internal float Need(int leg) => need[leg];

    // Only a wagon beside a conduit can wait for more.
    internal bool StopsBefore(int leg, float energy, float limit) =>
        leg > 0 && watts[leg - 1] > 0 && energy < Math.Min(limit, need[leg] + (watts[leg] > 0 ? 0 : Margin));

    /// <summary>The energy for the rest of the trip, as far as it fits into the battery.</summary>
    internal float Enough(int leg, float limit) => Math.Min(limit, enough[leg] + Margin);

    internal float CostTo(int leg)
    {
        float sum = 0;
        for (int i = 0; i < leg; i++) sum += cost[i];
        return sum;
    }

    internal Outlook Look(float charge, float fuel, float capacity, bool plugged = false, int from = 0)
    {
        int first = -1;
        double wait = 0;
        for (int i = from; i < cost.Length; i++)
        {
            float power = i == from ? Math.Max(watts[i], plugged ? WagonPower.Watts : 0) : watts[i - 1];
            float limit = capacity + fuel;
            if (power > 0 && charge + fuel < Math.Min(limit, need[i] + (watts[i] > 0 ? 0 : Margin)))
            {
                float target = Enough(i, limit) - fuel;
                if (first < 0) first = i;
                wait += Math.Max(0, target - charge) / PerSecond(power);
                charge = Math.Max(charge, target);
            }
            if (charge + fuel < need[i] - .001f && (i == from || power > 0)) return new(false, first, wait);
            charge = Math.Min(capacity, charge + gain[i] - cost[i]);
            if (charge >= 0) continue;
            fuel = Math.Max(0, fuel + charge);
            charge = 0;
        }
        return new(true, first, wait);
    }

    /// <summary>
    /// The shortest route, if the battery lasts from conduit to conduit. Otherwise a route along conduits that is not much longer.
    /// If the wagon has to stop and charge anyway, the route that takes the least time.
    /// </summary>
    internal static List<DriveLeg> Choose(List<DriveLeg> direct, Func<float, List<DriveLeg>> along, Chassis car, WagonReserves have)
    {
        if (direct is not { Count: > 0 }) return direct;
        var (outlook, cost, time) = Judge(direct);
        if (outlook.Fits) return direct;
        var best = direct;
        double least = outlook.Possible ? time : double.PositiveInfinity;
        float limit = outlook.Possible ? cost * LongestDetour : float.PositiveInfinity;
        foreach (float toll in Tolls)
        {
            if (along(toll) is not { Count: > 0 } route) continue;
            var (other, price, seconds) = Judge(route);
            if (!other.Possible || price > limit) continue;
            if (other.Fits && price <= cost * LongestDetour) return route;
            if (seconds >= least) continue;
            least = seconds;
            best = route;
        }
        return best;

        (Outlook, float, double) Judge(List<DriveLeg> route)
        {
            var schedule = new DriveSchedule(route.ToArray(), car, have.Speed);
            var forecast = new WagonForecast(route, schedule, have.Range);
            var found = forecast.Look(have.Charge, have.Fuel, have.Capacity, have.Plugged);
            return (found, forecast.Cost, schedule.Duration + found.Wait);
        }
    }
}
