using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectRimFactory.Wagons;

// Snapshot values are private to one planning pass. Only the map thread can commit a dispatch.
internal readonly record struct Demand(int X, int Z, int Material, int Count, int Stack, bool Frame, int Walk);
internal readonly record struct Pin(int Material, int Min, int Max, int Stack, bool Refilling = false);
internal sealed record Depot(int Id, int Reserve, Dictionary<int, int> Stock);
internal sealed record Commitment(int X, int Z, int Radius, Dictionary<int, int> Quantities,
    Depot[] Depots = null, Dictionary<int, int> OnBoard = null);
internal sealed record Vehicle(int Id, int X, int Z, int Radius, int Capacity, bool Drive, bool Auto,
    bool Plans, bool Frames, int Policy, float Speed, Dictionary<int, int> Cargo, Dictionary<int, int> Sources,
    Pin[] Pins, HashSet<int> Exclude, bool Wireless, bool Remote, int[] Avoid, Depot[] Depots = null, int DroneRange = 0);
internal sealed record Dispatch(int Id, int X, int Z, Dictionary<int, int> Targets);
internal static class WagonPlanner
{
    internal static Task<List<Dispatch>> Run(Vehicle[] fleet, Demand[] jobs, bool worker, CancellationToken token, Commitment[] arriving = null)
    {
        return worker ? Task.Run(() => Plan(fleet, jobs, token, arriving), token) : Task.FromResult(Plan(fleet, jobs, token, arriving));
    }

    private static int Distance(int x, int z, int a, int b) => Math.Abs(x - a) + Math.Abs(z - b);
    private static int Stacks(int count, int limit) => count <= 0 ? 0 : 1 + (count - 1) / Math.Max(1, limit);
    private static int Available(Vehicle v, int mat) =>
        !v.Remote ? int.MaxValue : v.Cargo.GetValueOrDefault(mat) + (v.Wireless ? v.Sources.GetValueOrDefault(mat) : 0);
    private static bool Wants(Vehicle v, Demand d) => (d.Frame ? v.Frames : v.Plans) && !v.Exclude.Contains(d.Material) &&
        (v.Auto || v.Pins.Any(p => p.Material == d.Material)) && Available(v, d.Material) > 0;
    private static bool DroneNear(Vehicle v, Demand d, int x, int z)
        => v.DroneRange > 0 && (x - d.X) * (x - d.X) + (z - d.Z) * (z - d.Z) <= v.DroneRange * v.DroneRange;
    private static bool Near(Vehicle v, Demand d, int x, int z) => Distance(x, z, d.X, d.Z) <= v.Radius || DroneNear(v, d, x, z);
    private sealed record Offer(Vehicle V, int X, int Z, double Gain);
    private static Offer Best(Vehicle v, Demand[] jobs, int[] left)
    {
        Offer best = new(v, v.X, v.Z, 0);
        if (!v.Drive) return best;
        var places = new HashSet<(int x, int z)> { (v.X, v.Z) };
        var groups = new Dictionary<(int, int), List<int>>();
        int pitch = Math.Max(3, v.Radius / 2);
        for (int i = 0; i < jobs.Length; i++)
        {
            var d = jobs[i];
            if (left[i] <= 0 || !Wants(v, d)) continue;
            var key = (d.X / pitch, d.Z / pitch);
            if (!groups.TryGetValue(key, out var group)) groups[key] = group = [];
            if (group.Count == 0 && !v.Avoid.Contains(d.X * 65536 + d.Z)) places.Add((d.X, d.Z));
            group.Add(i);
        }
        IEnumerable<int> Nearby(int x, int z)
        {
            for (int dx = (x - v.Radius) / pitch; dx <= (x + v.Radius) / pitch; dx++)
                for (int dz = (z - v.Radius) / pitch; dz <= (z + v.Radius) / pitch; dz++)
                    if (groups.TryGetValue((dx, dz), out var indices))
                        foreach (int i in indices) yield return i;
        }
        int spare = v.Capacity;
        Dictionary<int, int> dedicated = [];
        foreach (var pin in v.Pins)
        {
            dedicated[pin.Material] = Math.Min(spare * pin.Stack, pin.Max);
            spare -= Stacks(dedicated[pin.Material], pin.Stack);
        }
        foreach (var p in places)
        {
            int drive = Distance(v.X, v.Z, p.x, p.z);
            if (drive > 0 && drive <= 3) continue;
            double arrival = drive == 0 ? 0 : drive / v.Speed + 3;
            double saved = 0;
            int free = spare;
            var used = new Dictionary<int, int>();
            foreach (int i in Nearby(p.x, p.z))
            {
                var d = jobs[i];
                if (!Near(v, d, p.x, p.z)) continue;
                int walk = Math.Max(0, d.Walk - (DroneNear(v, d, p.x, p.z) ? 2 : Math.Max(2, Distance(p.x, p.z, d.X, d.Z))));
                if (walk <= 0 && drive > 0) continue;
                int old = used.GetValueOrDefault(d.Material);
                bool pinned = dedicated.TryGetValue(d.Material, out int cap);
                if (!pinned) cap = (free + Stacks(old, d.Stack)) * d.Stack;
                int qty = Math.Min(left[i], Math.Min(cap, Available(v, d.Material)) - old);
                if (qty <= 0) continue;
                if (!pinned) free -= Stacks(old + qty, d.Stack) - Stacks(old, d.Stack);
                used[d.Material] = old + qty;
                // A second load can still pay for itself at a very large site.
                // Prefer an unserved site when both trips save similar work.
                double share = left[i] == d.Count ? 1.0 : .60;
                double trips = (double)qty / Math.Min(75, d.Stack);
                saved += share * Math.Max(1, walk) * Math.Max(.24, trips) * (d.Frame ? 1.3 : 1);
            }
            double score = saved - arrival * 1.6;
            if (score > best.Gain) best = new(v, p.x, p.z, score);
        }
        return best;
    }

    // Reserve each in-flight load against the nearest outstanding projects first.
    // Commitments and depot inventories are copied so a cancelled pass can be retried.
    internal static List<Dispatch> Plan(Vehicle[] fleet, Demand[] jobs, CancellationToken cancel = default,
        IEnumerable<Commitment> arriving = null)
    {
        var left = jobs.Select(d => d.Count).ToArray();
        var result = new List<Dispatch>();
        var balances = new Dictionary<int, Dictionary<int, int>>();
        Dictionary<int, int> Stock(Depot source)
        {
            if (!balances.TryGetValue(source.Id, out var stock))
                balances[source.Id] = stock = new(source.Stock);
            return stock;
        }
        void Claim(Depot[] depots, Dictionary<int, int> targets, Dictionary<int, int> onBoard)
        {
            if (depots != null)
                foreach (var order in targets)
                {
                    int remaining = order.Value - (onBoard?.GetValueOrDefault(order.Key) ?? 0);
                    foreach (var source in depots)
                    {
                        if (remaining <= 0) break;
                        var stock = Stock(source);
                        int take = Math.Min(remaining, stock.GetValueOrDefault(order.Key) - source.Reserve);
                        if (take <= 0) continue;
                        stock[order.Key] -= take;
                        remaining -= take;
                    }
                }
        }
        if (arriving != null)
            foreach (var car in arriving)
            {
                Claim(car.Depots, car.Quantities, car.OnBoard);
                var cargo = new Dictionary<int, int>(car.Quantities);
                foreach (int i in Enumerable.Range(0, jobs.Length).OrderBy(i => Distance(car.X, car.Z, jobs[i].X, jobs[i].Z)))
                {
                    var d = jobs[i];
                    int qty = Math.Min(left[i], cargo.GetValueOrDefault(d.Material));
                    if (qty == 0 || Distance(car.X, car.Z, d.X, d.Z) > car.Radius) continue;
                    cargo[d.Material] -= qty; left[i] -= qty;
                }
            }
        var pool = fleet.OrderBy(v => v.Drive).ThenBy(v => v.Id)
            .Select(v => v.Depots == null ? v : v with { Sources = new Dictionary<int, int>() }).ToList();
        while (pool.Count > 0)
        {
            cancel.ThrowIfCancellationRequested();
            foreach (var vehicle in pool)
            {
                if (vehicle.Depots == null) continue;
                vehicle.Sources.Clear();
                foreach (var source in vehicle.Depots)
                    foreach (var pair in Stock(source))
                        vehicle.Sources[pair.Key] = vehicle.Sources.GetValueOrDefault(pair.Key) + Math.Max(0, pair.Value - source.Reserve);
            }
            var offer = pool[0].Drive ? pool.Select(v => Best(v, jobs, left)).OrderByDescending(o => o.Gain).First()
                                    : Best(pool[0], jobs, left);
            var (v, x, z, _) = offer;
            pool.Remove(v);
            var targets = new Dictionary<int, int>();
            var limits = new Dictionary<int, int>();
            int slots = v.Capacity;
            foreach (var p in v.Pins)
            {
                int max = Math.Min(p.Max, slots * p.Stack);
                if (max <= 0) continue;
                int qty = v.Cargo.GetValueOrDefault(p.Material);
                limits[p.Material] = max;
                targets[p.Material] = p.Refilling || qty < p.Min || p.Min == 0 ? max : Math.Min(max, qty);
                slots -= Stacks(max, p.Stack);
            }
            var wants = new List<(int index, double score)>();
            for (int i = 0; i < jobs.Length; i++)
            {
                var d = jobs[i];
                if (left[i] <= 0 || !Near(v, d, x, z) || !Wants(v, d)) continue;
                int dist = Distance(x, z, d.X, d.Z);
                double weight = v.Policy == 1 ? 1.0 / (1 + dist) : v.Policy == 2 ? 1.0 / left[i] :
                    Math.Max(1, d.Walk - dist) * Math.Min(left[i], d.Stack) / Math.Min(75.0, d.Stack);
                wants.Add((i, weight * (d.Frame ? 1.35 : 1)));
            }
            var claimed = new Dictionary<int, int>();
            foreach (var (i, _) in wants.OrderByDescending(p => p.score))
            {
                var d = jobs[i]; int m = d.Material, old = claimed.GetValueOrDefault(m);
                bool pinned = limits.TryGetValue(m, out int cap);
                if (!pinned) cap = (slots + Stacks(old, d.Stack)) * d.Stack;
                int qty = Math.Min(left[i], Math.Min(cap, Available(v, m)) - old);
                if (qty <= 0) continue;
                if (!pinned) slots -= Stacks(old + qty, d.Stack) - Stacks(old, d.Stack);
                left[i] -= qty; claimed[m] = old + qty;
                targets[m] = Math.Max(targets.GetValueOrDefault(m), old + qty);
            }
            Claim(v.Depots, targets, v.Cargo);
            result.Add(new(v.Id, x, z, targets));
        }
        return result;
    }
}
