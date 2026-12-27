using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Wagons;

public sealed class WagonFleet(Map map) : MapComponent(map), IDisposable
{
    internal readonly List<Wagon> Parked = [];
    internal readonly List<WagonTransit> Moving = [];
    private sealed record RouteWork(CancellationTokenSource Cancellation, Task<List<DriveLeg>> Task);
    private readonly Dictionary<Wagon, RouteWork> searches = [];
    private readonly SemaphoreSlim routeWorkers = new(2, 2);
    private readonly Dictionary<Wagon, (IntVec3 location, int until)> failed = [];
    private int due;
    private bool requested;
    private readonly WagonReach view = new();
    private readonly WagonDriveCharging charging = new(map);
    internal void Overlay(Wagon w) => view.Draw(w);
    internal void Request() => requested = true;
    // The bottom bar asks this several times a frame.
    internal int Count
    {
        get
        {
            int count = 0;
            foreach (var w in Parked) if (w.Faction == Faction.OfPlayer) count++;
            foreach (var t in Moving) if (t.Vehicle?.Faction == Faction.OfPlayer) count++;
            return count;
        }
    }
    internal IEnumerable<Wagon> Wagons => Parked.Concat(Moving.Select(t => t.Vehicle)).Where(w => w?.Faction == Faction.OfPlayer);
    // Wagons of one kind are counted from 1. Wagons from older saves get their numbers when the map loads.
    internal void Register(Wagon w)
    {
        if (w.Number == 0) w.Number = 1 + Parked.Concat(Moving.Select(t => t.Vehicle)).Where(o => o?.Model == w.Model).Max(o => o.Number);
    }
    internal void Forget(Wagon w)
    {
        Parked.Remove(w); CancelSearch(w); failed.Remove(w);
        if (view.Owner == w) view.Stop();
        Request();
    }
    /// <summary>The map in the wagon window. It stays when the window closes, so it is there at once the next time.</summary>
    internal readonly WagonMap Picture = new();
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        // A save is loaded on another thread, but only the main thread may read pictures.
        if (Count > 0) LongEventHandler.ExecuteWhenFinished(() => WagonMap.Prepare(map));
    }
    // Once per frame, also while the game is paused.
    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if (Parked.Count + Moving.Count > 0 && Find.CurrentMap == map && !Find.WindowStack.IsOpen<WagonWindow>()) Picture.Upkeep(map);
    }

    private bool hooks;
    internal void EnsureStorageHooks()
    {
        if (hooks) return;
        hooks = true;
        ConditionalPatchHelper.SetWagonMapActive(true);
    }
    public void Dispose()
    {
        view.Stop();
        Picture.Dispose();
        foreach (var wagon in searches.Keys.ToArray()) CancelSearch(wagon);
        foreach (var transit in Moving) transit.CancelRouteWorker();
        if (!hooks) return;
        hooks = false;
        ConditionalPatchHelper.SetWagonMapActive(false);
    }
    public override void MapRemoved() { Dispose(); base.MapRemoved(); }

    internal Task<List<DriveLeg>> Schedule(WagonRouteRequest request, CancellationToken token)
        => Task.Run(async () =>
        {
            await routeWorkers.WaitAsync(token).ConfigureAwait(false);
            try { return request.Run(token); }
            finally { routeWorkers.Release(); }
        }, token);

    private void CancelSearch(Wagon wagon)
    {
        if (!searches.Remove(wagon, out var search)) return;
        search.Cancellation.Cancel(); search.Cancellation.Dispose();
    }
    public override void MapComponentTick()
    {
        if (GravshipTransfer.Landing || GravshipTransfer.Departing) return;
        if (Parked.Count == 0 && Moving.Count == 0)
        {
            if (hooks) Dispose();
            return;
        }
        int now = Find.TickManager.TicksGame;
        for (int i = Moving.Count - 1; i >= 0; i--) Moving[i].Advance();
        if (now % Wagon.ChargeInterval == 0) charging.Run(Moving, Parked);
        if (now % 15 == 0 && view.Owner != null && !Find.Selector.IsSelected(view.Owner)) view.Stop();
        if (Parked.Count == 0) return;
        if (now >= due || requested && now % 15 == 0)
        {
            requested = false; due = now + 240;
            Coordinate(now);
        }
        int launched = 0;
        for (int i = Parked.Count - 1; i >= 0; i--)
        {
            Wagon w = Parked[i];
            if (now % Wagon.ChargeInterval == 0) w.ChargeFromGrid();
            if (!w.Ready) continue;
            if (now % 60 == 0) w.RefuelFromNetwork(now);
            if (now % 15 == 0)
            {
                w.Receive(now);
                w.TickDrones(now);
            }
            if (!w.Destination.IsValid || w.Servicing || w.Queue.Count != 0) continue;
            if (w.DronesAway > 0) { w.Status = "RFE_WagonWaitingDrones"; continue; }
            if (w.WaitsForEnergy) continue;
            if (!searches.TryGetValue(w, out var search))
            {
                if (launched > 0 || now < w.LastPark + w.Setup * 2 / 3) continue;
                if (!w.HasEnergy) { w.Status = "RFE_WagonFuel"; continue; }
                launched++;
                var request = WagonRoad.Request(map, w, WagonFreeDrive.At(WagonRoad.Location(w), w.Profile), w.Destination, w.Drive);
                if (request == null)
                {
                    failed[w] = (w.Destination, now + 2400);
                    w.Status = "RFE_WagonNoRoad"; w.Destination = IntVec3.Invalid;
                    Refuse(w);
                    continue;
                }
                var cancellation = new CancellationTokenSource();
                search = new(cancellation, Schedule(request, cancellation.Token));
                searches[w] = search; w.Status = "RFE_WagonRouting";
            }
            if (!search.Task.IsCompleted) continue;
            if (search.Task.IsFaulted) Log.ErrorOnce(search.Task.Exception.ToString(), 19107285);
            var result = search.Task.IsCompletedSuccessfully ? search.Task.Result : null;
            if (result is { Count: > 0 } legs)
            {
                if (WagonRoad.Busy(w)) { w.Status = "RFE_WagonWaiting"; continue; }
                if (WagonTransit.Depart(w, legs)) continue;
                if (w.WaitsForEnergy)
                {
                    // The route can change while the battery charges, so the wagon looks for it again.
                    CancelSearch(w);
                    Messages.Message("RFE_WagonWillLeave".Translate(w.Title), w, MessageTypeDefOf.NeutralEvent, historical: false);
                    continue;
                }
            }
            if (result == null || result.Count > 0)
            {
                failed[w] = (w.Destination, now + 2400);
                if (w.Status is not ("RFE_WagonFuel" or "RFE_WagonTooFar")) w.Status = "RFE_WagonNoRoad";
                Refuse(w);
            }
            else w.Status = "";
            CancelSearch(w); w.Destination = IntVec3.Invalid;
        }
    }

    // The window closes when the player chooses a place, so the reason appears on the screen.
    private static void Refuse(Wagon w)
    {
        if (!w.Drive) Messages.Message("RFE_WagonCannotLeave".Translate(w.Title, w.Explanation), w, MessageTypeDefOf.RejectInput, historical: false);
    }

    internal void Order(Wagon w, IntVec3 target)
    {
        CancelSearch(w); w.Destination = target; w.Status = ""; w.TripCost = 0;
        if (target.IsValid) w.Drive = false;
        Request();
    }
    internal void RouteSettingsChanged(Wagon w)
    {
        CancelSearch(w); failed.Remove(w);
        if (view.Owner == w) view.Stop();
        Request();
    }
    private void Service(Wagon w)
    {
        if (w.Servicing)
        {
            bool busy = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).Any(t => t is WagonFrame f && f.Target == w)
                || map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).Any(t => t is WagonBlueprint b && b.Target == w);
            if (!busy) { w.Servicing = false; w.Queue.Clear(); w.Status = ""; }
            return;
        }
        if (w.Queue.Count == 0) return;
        if (!w.CanInstall(w.Queue[0])) { w.Queue.Clear(); return; }
        Order(w, IntVec3.Invalid);
        w.Servicing = WagonConstruction.Begin(w, w.Queue[0]) != null;
        w.Status = w.Servicing ? "RFE_WagonFitting" : "RFE_WagonServiceSpace";
    }

    private void Coordinate(int now)
    {
        var cars = new List<Vehicle>();
        var materials = new Dictionary<int, ThingDef>();
        foreach (var w in Parked)
        {
            if (!w.Ready) continue;
            Service(w);
            w.Links.RemoveAll(l => l.Store == null || l.Store.Destroyed);
        }
        if (!Parked.Any(w => w.Ready && w.Enabled && !w.Destination.IsValid)) return;
        var needs = new List<Demand>();
        var nearby = new Dictionary<ThingDef, List<IntVec3>>();
        foreach (var group in new[] { ThingRequestGroup.BuildingFrame, ThingRequestGroup.Blueprint })
        {
            foreach (var thing in map.listerThings.ThingsInGroup(group))
            {
                if (thing.Faction != Faction.OfPlayer || thing is not IConstructible site || thing.IsForbidden(Faction.OfPlayer)
                    || thing is not (Blueprint_Build or Frame) || thing.IsBurning()) continue;
                foreach (var cost in site.TotalMaterialCost())
                {
                    int count = thing is IHaulEnroute enroute ? enroute.GetSpaceRemainingWithEnroute(cost.thingDef, null) : site.ThingCountNeeded(cost.thingDef);
                    if (count <= 0) continue;
                    var def = cost.thingDef;
                    int id = def.shortHash;
                    materials[id] = def;
                    int walk = 80;
                    // Sample the same sources once for a whole row of identical blueprints.
                    if (!nearby.TryGetValue(def, out var locations))
                    {
                        nearby[def] = locations = [];
                        int probes = 0;
                        foreach (var t in map.listerThings.ThingsOfDef(def))
                        {
                            if (++probes > 72) break;
                            if (t.Position.GetEdifice(map) is Wagon || StockReservations.Busy(map, t) || t.IsForbidden(Faction.OfPlayer)) continue;
                            locations.Add(t.Position);
                        }
                    }
                    foreach (var pos in locations) walk = Math.Min(walk, (pos - thing.Position).LengthManhattan);
                    needs.Add(new(thing.Position.x, thing.Position.z, id, count, def.stackLimit, thing is Frame, walk));
                }
            }
        }
        var seen = new Dictionary<Building, Dictionary<int, int>>();
        Depot[] Sources(Wagon w)
        {
            var depots = new List<Depot>();
            if (w.Network && w.Wireless)
                foreach (var link in w.Links)
                {
                    if (!link.Receives || !w.Valid(link)) continue;
                    if (!seen.TryGetValue(link.Store, out var stock))
                    {
                        stock = []; seen.Add(link.Store, stock);
                        // An archive can hold 10,000 stacks. Look only at what somebody wants.
                        var items = link.SupplyOnly ? materials.Values.SelectMany(def => w.SourceItems(link, def)) : w.SourceItems(link);
                        foreach (var t in items)
                        {
                            int m = t.def.shortHash;
                            stock[m] = stock.GetValueOrDefault(m) + t.stackCount;
                        }
                    }
                    depots.Add(new(link.Store.thingIDNumber, link.Reserve, stock));
                }
            return depots.ToArray();
        }
        foreach (var w in Parked)
            foreach (var p in w.Pins) materials[p.Material.shortHash] = p.Material;
        foreach (var w in Parked)
        {
            if (!w.Ready || !w.Enabled || w.Destination.IsValid) continue;
            bool mobile = w.Network && w.Drive && w.Queue.Count == 0 && w.HasEnergy && now >= w.LastPark + Math.Max(600, w.Setup);
            var pins = w.Pins.Select(p => p.Snapshot(w.Count(p.Material))).ToArray();
            var depots = Sources(w);
            var cargo = new Dictionary<int, int>();
            foreach (var t in w.Cargo) cargo[t.def.shortHash] = cargo.GetValueOrDefault(t.def.shortHash) + t.stackCount;
            int[] avoid = failed.TryGetValue(w, out var f) && now < f.until ? [f.location.x * 65536 + f.location.z] : [];
            cars.Add(new Vehicle(w.thingIDNumber, w.Position.x, w.Position.z, w.ServiceRadius, w.Capacity, mobile, w.Auto,
                w.UsePlans, w.UseFrames, w.Policy, w.Speed, cargo, [], pins, w.Excluded.Select(d => (int)d.shortHash).ToHashSet(), w.Wireless, w.Network && w.Wireless, avoid, depots,
                w.DronesEnabled && w.DronesDocked + w.DronesAway > 0 ? w.DroneRadius : 0));
        }
        if (cars.Count == 0) return;
        List<Commitment> arriving = [];
        void Commit(Wagon w, IEnumerable<Thing> items)
        {
            if (!w.Enabled || !w.Destination.IsValid || w.Targets.Count == 0) return;
            var cargo = new Dictionary<int, int>();
            foreach (var t in items) cargo[t.def.shortHash] = cargo.GetValueOrDefault(t.def.shortHash) + t.stackCount;
            arriving.Add(new(w.Destination.x, w.Destination.z, w.ServiceRadius,
                w.Targets.ToDictionary(kv => (int)kv.Key.shortHash, kv => kv.Value), Sources(w), cargo));
        }
        foreach (var w in Parked) if (w.Destination.IsValid) Commit(w, w.Cargo);
        foreach (var mover in Moving)
            if (!mover.StoppedInTransit) Commit(mover.Vehicle, mover.Items);
        foreach (var item in WagonPlanner.Plan(cars.ToArray(), needs.ToArray(), arriving: arriving))
        {
            var w = Parked.First(x => x.thingIDNumber == item.Id);
            w.Apply(item.Targets.ToDictionary(x => materials[x.Key], x => x.Value));
            if (w.Drive && w.Network && (item.X != w.Position.x || item.Z != w.Position.z))
            {
                w.Destination = new IntVec3(item.X, 0, item.Z);
            }
        }
    }
}

internal sealed class WagonReach
{
    internal Wagon Owner;
    private Task<byte[]> work;
    private CancellationTokenSource cancel;
    private int refresh;
    private Chassis spec;
    private byte[] mask;
    private static readonly Color[] Palette = [new(.28f, .94f, .61f), new(.98f, .75f, .29f), new(.35f, .71f, 1), new(.77f, .53f, 1), new(1, .42f, .61f), new(.66f, .75f, .79f)];
    private readonly Material[] overlays = new Material[6];
    internal static string Legend(Chassis car)
    {
        var parts = new List<string> { "RFE_WagonReach".Translate().Colorize(Palette[0]) };
        for (int i = car.Steering + 1; i <= (car.Wide ? 3 : 4); i++)
            parts.Add(("RFE_WagonGrade" + i).Translate().Colorize(Palette[i]));
        parts.Add("RFE_WagonTransitOnly".Translate().Colorize(Palette[5]));
        return string.Join(" · ", parts);
    }
    internal static Color Colour(int grade) => Palette[grade];
    internal void Stop()
    {
        cancel?.Cancel(); cancel?.Dispose(); cancel = null; work = null; Owner = null; mask = null;
    }
    internal void Draw(Wagon w)
    {
        if (!w.Spawned || Find.Selector.SingleSelectedThing != w) return;
        int now = Find.TickManager.TicksGame;
        if (Owner != w || spec != w.Profile || work == null && now >= refresh)
        {
            bool reuse = Owner == w && spec == w.Profile;
            var old = mask; Stop(); Owner = w; spec = w.Profile;
            if (reuse) mask = old;
            var start = WagonRoad.Location(w);
            var snapshot = WagonRoad.Snapshot(w.Map, w);
            var car = spec;
            cancel = new(); var token = cancel.Token;
            work = Task.Run(() => Flood(snapshot, car, start, token), token);
            refresh = now + 900;
        }
        if (work is { IsCompleted: true })
        {
            if (work.IsCompletedSuccessfully) mask = work.Result;
            else if (work.IsFaulted) Log.ErrorOnce(work.Exception.ToString(), 4325796);
            work = null;
        }
        if (mask == null) return;
        var rect = Find.CameraDriver.CurrentViewRect.ClipInsideMap(w.Map);
        int width = w.Map.Size.x;
        foreach (var c in rect)
        {
            byte rank = mask[c.z * width + c.x];
            if (rank == 255) continue;
            var color = Palette[rank]; color.a = .16f;
            CellRenderer.RenderCell(c, overlays[rank] ??= SolidColorMaterials.SimpleSolidColorMaterial(color));
        }
    }

    private static byte[] Flood(RouteGrid grid, Chassis car, Pose start, CancellationToken cancel)
    {
        int size = grid.Width * grid.Height;
        byte[] result = new byte[size]; Array.Fill(result, byte.MaxValue);
        // An integral obstacle map answers an all-clear swept rectangle in O(1).
        // Doorway and obstacle edges still use the precise swept footprint.
        int stride = grid.Width + 1;
        int[] obstacles = new int[stride * (grid.Height + 1)];
        for (int z = 0; z < grid.Height; z++)
        {
            int row = 0;
            for (int x = 0; x < grid.Width; x++)
            {
                if (grid.At(x, z) >= RouteGrid.Door) row++;
                obstacles[(z + 1) * stride + x + 1] = obstacles[z * stride + x + 1] + row;
            }
        }
        bool ClearBox(Pose p, DriveMotion m)
        {
            int x0 = p.X + m.MinX, x1 = p.X + m.MaxX + 1, z0 = p.Z + m.MinZ, z1 = p.Z + m.MaxZ + 1;
            if (x0 < 0 || z0 < 0 || x1 > grid.Width || z1 > grid.Height) return false;
            return obstacles[z1 * stride + x1] - obstacles[z1 * stride + x0] - obstacles[z0 * stride + x1] + obstacles[z0 * stride + x0] == 0;
        }
        int[] queue = null;
        byte[] visited = null;
        for (int grade = car.Steering; grade <= (car.Wide ? 3 : 4); grade++)
        {
            var mode = car with { Steering = grade };
            int states = mode.Flex && mode.Length == 3 ? 64 : 8;
            if (queue == null || queue.Length != size * states) { queue = new int[size * states]; visited = new byte[size * states]; }
            int Encode(Pose p) => (p.X + p.Z * grid.Width) * states + (states == 64 ? p.D * 8 + p.B : p.D);
            Pose Decode(int value)
            {
                int cell = value / states, heading = value % states;
                return new(cell % grid.Width, cell / grid.Width, states == 64 ? heading / 8 : heading, states == 64 ? heading % 8 : heading);
            }
            byte key = (byte)(grade + 1);
            queue[0] = Encode(start); visited[queue[0]] = key;
            int end = 1;
            bool augmented = false;
            for (int i = 0; i < end; i++)
            {
                if ((i & 255) == 0) cancel.ThrowIfCancellationRequested();
                var p = Decode(queue[i]);
                bool canPark = DriveGeometry.CanPark(grid, mode, p);
                for (int j = 0; j < (mode.Wide ? 4 : mode.Length); j++)
                {
                    var a = mode.Wide ? p.Head + new Point2(j & 1, j >> 1) : DriveGeometry.Part(p, j);
                    if (grid.At((int)a.X, (int)a.Z) == RouteGrid.Blocked) continue;
                    int index = (int)a.Z * grid.Width + (int)a.X;
                    if (canPark && result[index] >= 5) result[index] = grade == car.Steering ? (byte)0 : (byte)grade;
                    else if (grade == car.Steering && result[index] == 255) result[index] = 5;
                }
                foreach (var m in DriveMoves.For(mode, p))
                {
                    var n = m.To(p);
                    if ((uint)n.X >= (uint)grid.Width || (uint)n.Z >= (uint)grid.Height) continue;
                    int index = Encode(n);
                    if (visited[index] == key) continue;
                    if (!ClearBox(p, m) && DriveSearch.Terrain(grid, mode, p, m) < 0) continue;
                    visited[index] = key; queue[end++] = index;
                    if (grade == car.Steering)
                        foreach (var c in m.Mask)
                        {
                            int cell = (p.Z + c.Z) * grid.Width + p.X + c.X;
                            if (result[cell] == 255) result[cell] = 5;
                        }
                }
                if (i + 1 == end && !augmented)
                {
                    // The lattice is a cheap map-wide proof of reachability.
                    // Check nearby disconnected parking poses with the same
                    // continuous connector as routing, and flood onward from
                    // each verified connection. Bound this optional work.
                    augmented = true;
                    var candidates = new List<Pose>();
                    for (int dz = -8; dz <= 8; dz++)
                        for (int dx = -8; dx <= 8; dx++)
                        {
                            if (dx * dx + dz * dz > 64) continue;
                            for (int d = 0; d < 4; d++)
                            {
                                var candidate = new Pose(start.X + dx, start.Z + dz, d, d);
                                if ((uint)candidate.X >= (uint)grid.Width || (uint)candidate.Z >= (uint)grid.Height ||
                                    visited[Encode(candidate)] == key || !DriveGeometry.CanPark(grid, mode, candidate)) continue;
                                candidates.Add(candidate);
                            }
                        }
                    var initial = WagonFreeDrive.At(start, mode);
                    foreach (var candidate in candidates.OrderBy(c => (c.Head - start.Head).Length).Take(48))
                    {
                        cancel.ThrowIfCancellationRequested();
                        var connection = WagonFreeDrive.Local(grid, mode, initial, [candidate], cancel, 0);
                        if (connection == null) continue;
                        int index = Encode(candidate);
                        if (visited[index] == key) continue;
                        visited[index] = key;
                        queue[end++] = index;
                        if (grade == car.Steering)
                            foreach (var segment in connection)
                                foreach (var offset in segment.Step.Mask)
                                {
                                    int cell = (segment.From.Z + offset.Z) * grid.Width + segment.From.X + offset.X;
                                    if ((uint)cell < (uint)result.Length && result[cell] == 255) result[cell] = 5;
                                }
                    }
                }
            }
        }
        return result;
    }
}
