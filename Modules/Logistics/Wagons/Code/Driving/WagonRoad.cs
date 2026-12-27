using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Wagons;

internal static class WagonRoad
{
    internal static Rot4 Rotation(Pose pose) => new((5 - pose.D) & 3);
    internal static IntVec3 Cell(Point2 p) => new((int)Math.Round(p.X), 0, (int)Math.Round(p.Z));
    internal static Pose Location(Wagon w)
    {
        var r = w.OccupiedRect();
        int d = (5 - w.Rotation.AsInt) & 3;
        return new Pose(r.minX, r.minZ, d, d).Shift(w.Model == 1 ? default : Pose.Axes[d] * ((d < 2) ? w.Profile.Length - 1 : 0));
    }
    internal static IntVec3 Root(Wagon w, Pose p)
    {
        var min = p.Head;
        if (w.Model != 1 && p.D < 2) min = p.Part(w.Profile.Length - 1);
        var rect = GenAdj.OccupiedRect(IntVec3.Zero, Rotation(p), w.def.size);
        return Cell(min) - new IntVec3(rect.minX, 0, rect.minZ);
    }

    private static bool IsFloorInfrastructure(ThingDef def)
    {
        return def.building?.isPowerConduit == true ||
            (def.passability == Traversability.Standable &&
             def.Fillage == FillCategory.None &&
             !def.IsEdifice() &&
             (def.altitudeLayer is AltitudeLayer.Conduits or AltitudeLayer.FloorEmplacement ||
              def.drawStyleCategory?.defName == "Conduits" ||
              def.GetModExtension<ModExtension_Conveyor>()?.underground == true));
    }

    private static bool IsFloorConstruction(Thing thing)
    {
        if (thing is not (Blueprint or Frame)) return false;
        return thing.def.entityDefToBuild switch
        {
            TerrainDef terrain => terrain.passability != Traversability.Impassable,
            ThingDef target => IsFloorInfrastructure(target),
            _ => false
        };
    }

    private static bool CanParkOnConstruction(Wagon wagon, Thing construction)
    {
        var target = construction.def.entityDefToBuild;
        if (target is TerrainDef terrain && !terrain.affordances.Contains(wagon.def.terrainAffordanceNeeded))
            return false;
        // Check all stages, including replacement of the blueprint by a
        // frame and completion while the wagon is still parked.
        return !GenSpawn.SpawningWipes(wagon.def, construction.def) &&
            !GenSpawn.SpawningWipes(target, wagon.def) &&
            !GenSpawn.SpawningWipes(wagon.def, target) &&
            (target.frameDef == null || !GenSpawn.SpawningWipes(target.frameDef, wagon.def)) &&
            !GenConstruct.BlocksConstruction(construction, wagon);
    }

    internal static byte Tile(Map map, IntVec3 cell, Wagon w)
    {
        if (!cell.InBounds(map) || cell.Fogged(map) || !cell.Walkable(map) || cell.ContainsStaticFire(map)) return RouteGrid.Blocked;
        var ed = cell.GetEdifice(map);
        if (ed is Building_Door door)
            return door.Faction == w.Faction && !door.IsForbidden(w.Faction) && !door.IsBurning() ? RouteGrid.Door : RouteGrid.Blocked;
        if (ed != null && ed != w && !IsFloorConstruction(ed)) return RouteGrid.Blocked;
        var terrain = cell.GetTerrain(map);
        if (!terrain.affordances.Contains(w.def.terrainAffordanceNeeded)) return RouteGrid.Blocked;
        bool transient = cell.GetZone(map) != null;
        bool tree = false;
        var list = cell.GetThingList(map);
        for (int j = 0; j < list.Count; j++)
        {
            var thing = list[j];
            if (thing == w) continue;
            if (thing is Plant plant && plant.def.plant.IsTree)
            {
                if (!WagonClearing.Eligible(w, map, plant)) return RouteGrid.Blocked;
                tree = true;
                continue;
            }
            // Compatible floor work can continue underneath a parked
            // wagon. Keep incompatible work transit-only to protect both
            // the construction and the wagon when either is spawned.
            if (thing is Blueprint or Frame)
            {
                if (!IsFloorConstruction(thing)) return RouteGrid.Blocked;
                if (!CanParkOnConstruction(w, thing)) transient = true;
                continue;
            }
            // Floor-level infrastructure can share a cell with a parked wagon.
            // Respect the game's wipe rules even for passable conduits.
            if (thing is Building && IsFloorInfrastructure(thing.def))
            {
                if (GenSpawn.SpawningWipes(w.def, thing.def)) transient = true;
                continue;
            }
            if (thing is Building) return RouteGrid.Blocked;
            if (thing.def.category == ThingCategory.Item || thing is Plant || GenSpawn.SpawningWipes(w.def, thing.def)) transient = true;
        }
        return tree ? RouteGrid.Tree : transient ? RouteGrid.Transit : (byte)Math.Clamp(terrain.pathCost, 0, 60);
    }

    internal static RouteGrid Snapshot(Map map, Wagon w, WagonTransit ignore = null)
    {
        int width = map.Size.x, height = map.Size.z;
        byte[] cells = new byte[width * height];
        Dictionary<int, float> cutting = null;
        for (int z = 0, i = 0; z < height; z++)
            for (int x = 0; x < width; x++, i++)
            {
                var cell = new IntVec3(x, 0, z);
                cells[i] = Tile(map, cell, w);
                if (cells[i] == RouteGrid.Tree && WagonClearing.At(w, map, cell) is { } plant)
                    (cutting ??= [])[i] = WagonClearing.Cost(w, plant);
            }
        foreach (var transit in map.GetComponent<WagonFleet>().Moving)
            if (transit != ignore) foreach (var c in transit.Claimed) cells[c.x + c.z * width] = RouteGrid.Blocked;
        return new RouteGrid(width, height, cells, cutting);
    }

    internal static bool Available(Map map, Wagon w, Pose p, bool future = false)
    {
        if (p.D >= 4 || p.B != p.D) return false;
        var r = GenAdj.OccupiedRect(Root(w, p), Rotation(p), w.def.size);
        foreach (var c in r)
        {
            byte tile = Tile(map, c, w);
            if (tile >= RouteGrid.Transit || tile == RouteGrid.Tree && !future ||
                c.GetFirstPawn(map) != null || map.reservationManager.IsReserved(c)) return false;
        }
        return true;
    }
    internal static bool Busy(Wagon w)
    {
        var map = w.Map;
        return StockReservations.Busy(map, w) || w.Cargo.Any(t => StockReservations.Busy(map, t) || t.IsBurning())
            || w.AllSlotCellsList().Any(c => map.reservationManager.IsReserved(c) || c.GetFirstPawn(map) != null);
    }
    // Snapshot all game-dependent data on the map thread. Both the coarse
    // search and the continuous local search operate only on this snapshot.
    internal static WagonRouteRequest Request(Map map, Wagon w, Body[] start, IntVec3 destination,
        bool automatic, WagonTransit ignore = null, bool recovery = false)
    {
        var grid = Snapshot(map, w, ignore);
        var car = w.Profile;
        int radius = recovery ? 5 : automatic ? Math.Min(5, Math.Max(2, w.ServiceRadius / 3)) : 0;
        var goals = new List<Pose>();
        for (int dz = -radius; dz <= radius; dz++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (Math.Abs(dx) + Math.Abs(dz) > radius) continue;
                var root = destination + new IntVec3(dx, 0, dz);
                if (!root.InBounds(map)) continue;
                if (automatic && !recovery && (!GenSight.LineOfSight(root, destination, map, true) ||
                    !map.reachability.CanReach(root, destination, PathEndMode.Touch, TraverseParms.For(TraverseMode.PassDoors)))) continue;
                for (int i = 0; i < 4; i++)
                {
                    var offset = Root(w, new Pose(0, 0, i, i));
                    var goal = new Pose(root.x - offset.x, root.z - offset.z, i, i);
                    if (DriveGeometry.CanPark(grid, car, goal)) goals.Add(goal);
                }
            }
        return goals.Count == 0 ? null : new(grid, car, start, goals.ToArray())
        {
            Wires = w.Network ? Wires(map, w) : null,
            Reserves = w.Network ? new(w.Charge, w.Tank.Fuel, w.BatteryCapacity, w.Range, w.Speed, w.Spawned && w.TakesPower) : null
        };
    }

    // The game already keeps a list of the wires in every net.
    internal static WagonWires Wires(Map map, Wagon w)
    {
        float[] cells = null;
        bool outage = map.gameConditionManager.ElectricityDisabled(map);
        int width = map.Size.x;
        foreach (var net in map.powerNetManager.AllNetsListForReading)
        {
            float watts = outage ? 0 : WagonDriveCharging.Offer(net, w);
            foreach (var wire in net.transmitters)
            {
                if (wire.parent.def.building is { allowWireConnection: false }) continue;
                var cell = wire.parent.Position;
                (cells ??= new float[width * map.Size.z])[cell.z * width + cell.x] = Math.Max(WagonWires.Dead, watts);
            }
        }
        float links = outage || w.Level(Module.PowerLink) == 0 ? 0 : w.Links.Where(l => l.Power && w.Reachable(l))
            .Select(l => l.Store.GetComp<CompPowerTrader>()?.PowerNet).Where(n => n != null).Distinct().Sum(n => WagonDriveCharging.Offer(n, w));
        if (cells == null && links <= 0) return null;
        return new(width, map.Size.z, cells ?? new float[width * map.Size.z], w.WireReach, Math.Min(WagonPower.Watts, links));
    }
}

public sealed class WagonTransit : ThingWithComps, IThingHolder
{
    private ThingOwner<Thing> hold;
    private List<int> poses = [], moves = [], time = [];
    private int leg, elapsed, wait, stalled;
    // The original lists remain readable for saves made while a legacy trip
    // was in progress. New routes use separate eight-heading serialization.
    private int driveVersion;
    private List<int> drivePoses = [], driveMoves = [];
    private List<float> driveTerrain = [], driveCosts = [];
    private List<int> driveEnds = [];
    private List<string> driveFree = [];
    private List<int> driveWires = [];
    private List<float> driveWatts = [];
    private double clock, previousClock;
    private List<double> revisedTimes = [], revisedSpeeds = [];
    private IntVec3 pendingDestination = IntVec3.Invalid;
    private CancellationTokenSource routeCancellation;
    private Task<List<DriveLeg>> replacementTask;
    private int replacementJoin, earliestJoin, replacementAttempts;
    private double replacementLead = .9;
    private static readonly AccessTools.FieldRef<TickManager, float> TickDebt =
        AccessTools.FieldRefAccess<TickManager, float>("realTimeToTickThrough");
    private double RenderClock
    {
        get
        {
            var manager = Find.TickManager;
            if (manager == null || manager.Paused || manager.TickRateMultiplier <= 0) return clock;
            return previousClock + (clock - previousClock) * Math.Clamp(1 + TickDebt(manager) * 60 * manager.TickRateMultiplier, 0, 1);
        }
    }
    internal int RenderLeg => Continuous && schedule != null ? schedule.LegAt(RenderClock) : leg;
    private DriveLeg[] trip;
    private DriveSchedule schedule;
    private WagonForecast forecast;
    // The energy the wagon waits for beside the last conduit before a long way without one, or zero.
    private float waitingFor;
    internal float WaitingFor => waitingFor;
    internal bool Continuous => driveVersion >= 2;
    internal bool StoppedInTransit => suspended;
    internal DriveLeg[] Trip => trip;
    // The wire beside the current leg, and whether it gave power at the last check.
    internal IntVec3 Wire
    {
        get
        {
            int cell = HasDriveLeg ? WagonWires.Cell(trip[leg].Wire) : -1;
            return cell < 0 ? IntVec3.Invalid : new IntVec3(cell % Map.Size.x, 0, cell / Map.Size.x);
        }
    }
    internal bool Charging;
    internal bool HasDriveLeg => Continuous && trip != null && leg < trip.Length;
    private bool stopping;
    private bool suspended;
    private int retryAt;
    private bool automaticRecovery;
    private bool recoveryParking;
    private double brakeSpeed = -1;
    private double clearingResumeSpeed = -1;
    private Plant cuttingTree;
    private IntVec3 cuttingCell = IntVec3.Invalid;
    private int cuttingTicks;
    private int nextTreeCheck;
    internal IntVec3 CuttingCell => cuttingCell;
    internal bool Cutting => cuttingCell.IsValid && brakeSpeed == 0;
    // A trip from an older save has paid for its whole route. This is what it cost, and the part of it that came from the battery.
    private float prepaid, prepaidCharge;
    // The part of the route cost that is paid. A wagon pays while it drives, so it can leave with less than the whole trip needs.
    private bool paysWhileDriving;
    private double paid;
    private void PayForDriving()
    {
        double total = trip.Sum(s => s.Cost), unused = UnusedDriveCost(), driven = total - unused;
        if (!paysWhileDriving)
        {
            if (prepaid > 0 && total > 0) Return((float)(prepaid * unused / total));
            prepaid = prepaidCharge = 0;
            paysWhileDriving = true;
            paid = driven;
        }
        if (driven <= paid) return;
        Vehicle.Spend((float)((driven - paid) / Vehicle.Range));
        paid = driven;
    }
    private bool Affords(WagonForecast plan, int from) =>
        plan.Look(Vehicle.Charge, Vehicle.Tank.Fuel, Vehicle.BatteryCapacity, from: from).Possible;
    private void Return(float amount)
    {
        amount = Math.Min(amount, prepaid);
        if (amount <= 0) return;
        float charge = WagonPower.Returned(amount, prepaid, prepaidCharge);
        Vehicle.GiveBack(charge, amount - charge);
        prepaidCharge = Math.Max(0, prepaidCharge - charge);
        prepaid -= amount;
    }
    internal readonly HashSet<IntVec3> Claimed = [];
    internal Wagon Vehicle => hold.Count == 0 ? null : hold[0] as Wagon;
    internal IEnumerable<Thing> Items => hold.Skip(1);
    internal Pose Here => Pose.Decode(poses[leg], Map.Size.x);
    internal Motion Step => leg >= moves.Count ? null : RouteSearch.Moves(Vehicle.Profile, Here).First(m => (int)m.Kind == moves[leg]);
    internal float Pads => Mathf.Clamp01(wait * 3f / Vehicle.Setup);
    internal double Progress => leg >= time.Count ? 1 : (double)elapsed / time[leg];
    public WagonTransit() => hold = new ThingOwner<Thing>(this, false);
    public ThingOwner GetDirectlyHeldThings() => hold;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, hold);
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref hold, "wagonHold", this);
        Scribe_Collections.Look(ref poses, "poses", LookMode.Value);
        Scribe_Collections.Look(ref moves, "moves", LookMode.Value);
        Scribe_Collections.Look(ref time, "duration", LookMode.Value);
        Scribe_Values.Look(ref leg, "leg");
        Scribe_Values.Look(ref elapsed, "elapsed");
        Scribe_Values.Look(ref wait, "wait");
        Scribe_Values.Look(ref stalled, "stalled");
        Scribe_Values.Look(ref stopping, "stopRequested");
        Scribe_Values.Look(ref prepaid, "prepaid");
        Scribe_Values.Look(ref prepaidCharge, "prepaidCharge");
        Scribe_Values.Look(ref paysWhileDriving, "paysWhileDriving");
        Scribe_Values.Look(ref paid, "paidCost");
        Scribe_Values.Look(ref waitingFor, "waitingForCharge");
        Scribe_Values.Look(ref driveVersion, "driveVersion");
        Scribe_Collections.Look(ref drivePoses, "drivePoses", LookMode.Value);
        Scribe_Collections.Look(ref driveMoves, "driveMoves", LookMode.Value);
        Scribe_Collections.Look(ref driveTerrain, "driveTerrain", LookMode.Value);
        Scribe_Collections.Look(ref driveCosts, "driveCosts", LookMode.Value);
        Scribe_Collections.Look(ref driveEnds, "driveEnds", LookMode.Value);
        Scribe_Collections.Look(ref driveFree, "driveFree", LookMode.Value);
        Scribe_Collections.Look(ref driveWires, "driveWires", LookMode.Value);
        Scribe_Collections.Look(ref driveWatts, "driveWatts", LookMode.Value);
        Scribe_Values.Look(ref clock, "driveClock");
        Scribe_Collections.Look(ref revisedTimes, "revisedTimes", LookMode.Value);
        Scribe_Collections.Look(ref revisedSpeeds, "revisedSpeeds", LookMode.Value);
        Scribe_Values.Look(ref pendingDestination, "pendingDestination", IntVec3.Invalid);
        Scribe_Values.Look(ref suspended, "suspendedInTransit");
        Scribe_Values.Look(ref brakeSpeed, "brakeSpeed", -1);
        Scribe_Values.Look(ref automaticRecovery, "automaticRecovery");
        Scribe_Values.Look(ref recoveryParking, "recoveryParking");
        Scribe_References.Look(ref cuttingTree, "cuttingTree");
        Scribe_Values.Look(ref cuttingCell, "cuttingCell", IntVec3.Invalid);
        Scribe_Values.Look(ref cuttingTicks, "cuttingTicks");
        Scribe_Values.Look(ref clearingResumeSpeed, "clearingResumeSpeed", -1);
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        map.GetComponent<WagonFleet>().Moving.Add(this);
        if (Vehicle != null) map.GetComponent<WagonFleet>().Register(Vehicle);
        if (Continuous) RestoreDrive();
        Reclaim();
    }
    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        CancelRouteWorker();
        Map.GetComponent<WagonFleet>().Moving.Remove(this);
        base.DeSpawn(mode);
    }
    private void Reclaim()
    {
        Claimed.Clear();
        if (Continuous)
        {
            if (suspended)
            {
                var occupied = new HashSet<StepCell>();
                WagonFreeDrive.Cover(occupied, CurrentBodies(), Vehicle.Profile, trip[schedule.LegAt(clock)]);
                foreach (var c in occupied)
                    if (new IntVec3(c.X, 0, c.Z).InBounds(Map)) Claimed.Add(new(c.X, 0, c.Z));
                return;
            }
            for (int i = leg; i < trip.Length; i++)
            {
                var s = trip[i];
                foreach (var c in s.Step.Mask)
                {
                    var cell = new IntVec3(s.From.X + c.X, 0, s.From.Z + c.Z);
                    if (cell.InBounds(Map)) Claimed.Add(cell);
                }
            }
            return;
        }
        for (int i = leg; i < moves.Count; i++)
        {
            var p = Pose.Decode(poses[i], Map.Size.x);
            var m = RouteSearch.Moves(Vehicle.Profile, p).First(o => (int)o.Kind == moves[i]);
            foreach (var c in m.Mask) Claimed.Add(new IntVec3(p.X + c.X, 0, p.Z + c.Z));
        }
    }
    private void SetRoute(List<RouteSearch.Leg> route, Wagon w, int width)
    {
        poses.Clear(); moves.Clear(); time.Clear();
        leg = elapsed = stalled = 0;
        foreach (var s in route)
        {
            poses.Add(s.From.Index(width)); moves.Add((int)s.Step.Kind);
            time.Add((int)Math.Ceiling(60 * s.Cost / w.Speed));
        }
        var last = route[^1]; poses.Add(last.Step.To(last.From).Index(width));
    }


    private void SetDriveRoute(List<DriveLeg> route, Wagon w, int width)
    {
        CancelRouteWorker();
        earliestJoin = replacementAttempts = 0;
        replacementLead = .9;
        driveVersion = 3;
        suspended = false;
        brakeSpeed = -1;
        ResetCut();
        clearingResumeSpeed = -1;
        waitingFor = 0;
        paysWhileDriving = true;
        paid = 0;
        clock = previousClock = 0; leg = elapsed = stalled = 0;
        trip = route.ToArray();
        revisedTimes = []; revisedSpeeds = [];
        PersistDriveRoute(width);
        schedule = new DriveSchedule(trip, w.Profile, w.Speed);
        forecast = new(trip, schedule, w.Range);
    }

    private void PersistDriveRoute(int width)
    {
        drivePoses = trip.Select(s => DriveGeometry.Encode(s.From, width)).ToList();
        driveMoves = trip.Select(s => s.Step.Id).ToList();
        driveTerrain = trip.Select(s => s.Terrain).ToList();
        driveCosts = trip.Select(s => s.Cost).ToList();
        driveEnds = trip.Select(s => DriveGeometry.Encode(s.Step.To(s.From), width)).ToList();
        driveWires = trip.Select(s => s.Wire).ToList();
        driveWatts = trip.Select(s => s.Watts).ToList();
        driveFree = trip.Select(s => s.Step.IsFree ? s.Step.SaveFree() : "").ToList();
        var last = trip[^1];
        drivePoses.Add(DriveGeometry.Encode(last.Step.To(last.From), width));
    }

    private void RestoreDrive()
    {
        if (trip != null) return;
        trip = new DriveLeg[driveMoves.Count];
        for (int i = 0; i < trip.Length; i++)
        {
            var p = DriveGeometry.Decode(drivePoses[i], Map.Size.x);
            DriveMotion m;
            if (driveMoves[i] == -1)
            {
                var end = DriveGeometry.Decode(driveEnds[i], Map.Size.x);
                m = DriveMotion.RestoreFree(Vehicle.Profile, end with { X = end.X - p.X, Z = end.Z - p.Z }, driveFree[i]);
            }
            else m = DriveMoves.For(Vehicle.Profile, p).First(s => s.Id == driveMoves[i]);
            // A trip from an older save has no wires and goes on without charging.
            trip[i] = new(p, m, driveCosts[i], driveTerrain[i], Wire: driveWires?.Count == trip.Length ? driveWires[i] : 0,
                Watts: driveWatts?.Count == trip.Length ? driveWatts[i] : 0);
        }
        schedule = new DriveSchedule(trip, Vehicle.Profile, Vehicle.Speed, savedTimes: revisedTimes, savedSpeeds: revisedSpeeds);
        forecast = new(trip, schedule, Vehicle.Range);
        previousClock = clock;
    }

    internal Pose DriveHere => Continuous ? DriveGeometry.Decode(drivePoses[Math.Min(leg, drivePoses.Count - 1)], Map.Size.x) : Here;
    private Body[] CurrentBodies()
    {
        int index = schedule.LegAt(clock);
        return WagonFreeDrive.At(trip[index], Vehicle.Profile, schedule.Distance(index, clock));
    }

    private bool DockCurrent()
    {
        if (!WagonFreeDrive.TryLattice(CurrentBodies(), Vehicle.Profile, out var p) || !WagonRoad.Available(Map, Vehicle, p)) return false;
        Park(p);
        return true;
    }
    internal Body DriveBody(int section, out double yaw, bool render = true)
    {
        if (Continuous)
        {
            double t = render ? RenderClock : clock;
            return schedule.Sample(schedule.LegAt(t), t, section, out yaw);
        }
        var p = Here;
        var profile = Vehicle.Profile;
        var sample = Step?.Sample(Progress, section) ?? new Body(
            profile.Flex ? p.Part(section) - p.Head : p.Centre(profile) - p.Head,
            p.D * Math.PI * .5, 0, 0);
        yaw = sample.Angle - p.D * Math.PI * .5;
        return sample with { Centre = sample.Centre + p.Head };
    }

    internal static bool Depart(Wagon w, List<DriveLeg> route)
    {
        var map = w.Map;
        if (!w.Ready || route.Count == 0 || w.DronesAway > 0 || WagonRoad.Busy(w) || w.Queue.Count > 0 || w.Cargo.Count() > w.Capacity) return false;
        var cost = route.Sum(x => x.Cost) / w.Range;
        if (cost > w.Energy) w.RefuelFromNetwork(Find.TickManager.TicksGame);
        w.TripCost = NeededToLeave(w, route);
        if (w.TripCost > w.Energy) { w.Status = w.TooFar ? "RFE_WagonTooFar" : "RFE_WagonFuel"; return false; }
        var end = route[^1].Step.To(route[^1].From);
        if (!WagonRoad.Available(map, w, end, future: true)) return false;
        var fleet = w.Fleet;
        foreach (var s in route)
            foreach (var a in s.Step.Mask)
            {
                var c = new IntVec3(s.From.X + a.X, 0, s.From.Z + a.Z);
                if (WagonRoad.Tile(map, c, w) == RouteGrid.Blocked || fleet.Moving.Any(t => t.Claimed.Contains(c))) return false;
            }
        var mover = (WagonTransit)ThingMaker.MakeThing(WagonDefs.RFE_WagonTransit);
        mover.SetDriveRoute(route, w, map.Size.x); mover.wait = w.Setup / 3;
        bool selected = Find.Selector.IsSelected(w);
        var cargo = w.Cargo.ToList();
        var cell = w.Position;
        w.TripCost = 0;
        w.Destination = WagonRoad.Root(w, end);
        // Storage that leaves the map scatters the stacks above the limit of a bare cell.
        // They would merge with each other or stay behind, so the cargo goes first.
        foreach (var item in cargo) item.DeSpawn();
        w.DeSpawn();
        mover.hold.TryAdd(w, false);
        foreach (var item in cargo) mover.hold.TryAdd(item, false);
        GenSpawn.Spawn(mover, cell, map);
        if (selected && Find.CurrentMap == map) Find.Selector.Select(mover, false, false);
        return true;
    }

    // Less than the whole trip, if the wagon can charge on the way.
    private static float NeededToLeave(Wagon w, List<DriveLeg> route)
    {
        const float close = 4;
        float fuel = w.Tank.Fuel;
        var plan = new WagonForecast(route, new DriveSchedule(route.ToArray(), w.Profile, w.Speed), w.Range);
        var look = plan.Look(w.Charge, fuel, w.BatteryCapacity, w.TakesPower);
        if (look.Fits) return 0;
        if (!look.Possible) return plan.Need(0) > w.Energy && look.FirstStop < 0 ? plan.Need(0) : plan.Cost;
        // It would stop to charge right after leaving, so it charges here.
        return w.TakesPower && plan.CostTo(look.FirstStop) * w.Range < close ? plan.Enough(look.FirstStop, w.BatteryCapacity + fuel) - .001f : 0;
    }

    private bool Clear(Pose p, Motion m)
    {
        bool clear = true;
        foreach (var a in m.Mask)
        {
            var c = new IntVec3(p.X + a.X, 0, p.Z + a.Z);
            if (WagonRoad.Tile(Map, c, Vehicle) is RouteGrid.Blocked or RouteGrid.Tree) return false;
            if (c.GetEdifice(Map) is Building_Door door)
            {
                door.StartManualOpenBy(null);
                if (door.TicksTillFullyOpened > 0) clear = false;
            }
        }
        return clear;
    }

    private bool ClearDrive(DriveLeg s, bool openDoors) => ClearDrive(s, openDoors, out _);

    private bool ClearDrive(DriveLeg s, bool openDoors, out bool obstruction)
    {
        bool clear = true;
        obstruction = false;
        foreach (var a in s.Step.Mask)
        {
            var c = new IntVec3(s.From.X + a.X, 0, s.From.Z + a.Z);
            byte tile = WagonRoad.Tile(Map, c, Vehicle);
            if (tile == RouteGrid.Blocked || (tile == RouteGrid.Door && !s.Step.DoorSafe))
            {
                obstruction = true;
                return false;
            }
            if (c.GetEdifice(Map) is Building_Door door)
            {
                if (openDoors) door.StartManualOpenBy(null);
                if (door.TicksTillFullyOpened > 0) clear = false;
            }
        }
        return clear;
    }

    internal void CancelRouteWorker()
    {
        routeCancellation?.Cancel();
        routeCancellation?.Dispose();
        routeCancellation = null;
        replacementTask = null;
    }

    private void StopTravel()
    {
        CancelRouteWorker();
        ResetCut();
        waitingFor = 0;
        pendingDestination = IntVec3.Invalid;
        stopping = true;
        Vehicle.Drive = false;
        if (suspended) Vehicle.Destination = IntVec3.Invalid;
    }

    internal void ClearingChanged()
    {
        if (Vehicle.ClearRoad || !cuttingCell.IsValid) return;
        ResetCut();
        Suspend();
    }

    internal void ChangeDestination(IntVec3 destination)
    {
        if (!Spawned || Vehicle?.Faction != Faction.OfPlayer || !destination.InBounds(Map)) return;
        if (cuttingCell.IsValid)
        {
            ResetCut();
            Suspend();
            stopping = false;
        }
        CancelRouteWorker();
        pendingDestination = destination;
        earliestJoin = 0;
        replacementAttempts = 0;
        replacementLead = .9;
        if (!suspended) stopping = false;
        automaticRecovery = false;
        recoveryParking = false;
        Vehicle.Drive = false;
        // A trip loaded from the old format finishes its current safe
        // manoeuvre, then picks up the new destination after parking.
        if (!Continuous) stopping = true;
    }

    private void StartReplacement()
    {
        if (suspended)
        {
            var recovery = WagonRoad.Request(Map, Vehicle, CurrentBodies(), pendingDestination, false, this, recoveryParking);
            if (recovery == null) { RejectReplacement("RFE_WagonNoRoad"); return; }
            int index = schedule.LegAt(clock);
            double distance = schedule.Distance(index, clock);
            recovery = recovery with { Retreat = WagonFreeDrive.Retreat(recovery.Grid, Vehicle.Profile, trip[index], distance) };
            replacementJoin = -1;
            StartWorker(recovery);
            return;
        }
        if (!HasDriveLeg || earliestJoin > trip.Length) return;
        replacementJoin = Math.Max(leg + 1, earliestJoin);
        if (replacementJoin > trip.Length) replacementJoin = trip.Length;
        // Give the search a short look-ahead while preserving the currently
        // executed manoeuvre. A late result is discarded and replanned.
        while (replacementJoin < trip.Length && schedule.End(replacementJoin - 1) - clock < replacementLead)
            replacementJoin++;
        var boundary = trip[replacementJoin - 1];
        var start = WagonFreeDrive.At(boundary, Vehicle.Profile, boundary.Step.Length);
        var search = WagonRoad.Request(Map, Vehicle, start, pendingDestination, false, this);
        if (search == null) { RejectReplacement("RFE_WagonNoRoad"); return; }
        StartWorker(search);
    }

    private void StartWorker(WagonRouteRequest request)
    {
        routeCancellation = new CancellationTokenSource();
        replacementTask = Map.GetComponent<WagonFleet>().Schedule(request, routeCancellation.Token);
    }

    private void RejectReplacement(string reason)
    {
        CancelRouteWorker();
        pendingDestination = IntVec3.Invalid;
        if (!automaticRecovery) Messages.Message(reason.Translate(), this, MessageTypeDefOf.RejectInput, historical: false);
        else recoveryParking = !recoveryParking;
        automaticRecovery = false;
    }

    private bool ValidateReplacement(List<DriveLeg> suffix, Pose end)
    {
        if (!WagonRoad.Available(Map, Vehicle, end, future: true)) return false;
        var fleet = Map.GetComponent<WagonFleet>();
        foreach (var step in suffix)
            foreach (var offset in step.Step.Mask)
            {
                var c = new IntVec3(step.From.X + offset.X, 0, step.From.Z + offset.Z);
                byte tile = WagonRoad.Tile(Map, c, Vehicle);
                if (tile == RouteGrid.Blocked || tile == RouteGrid.Door && !step.Step.DoorSafe ||
                    fleet.Moving.Any(m => m != this && m.Claimed.Contains(c))) return false;
            }
        return true;
    }

    private void ProcessReplacement()
    {
        if (!pendingDestination.IsValid || !suspended && (!HasDriveLeg || stopping)) return;
        if (replacementTask == null) { StartReplacement(); return; }
        if (!replacementTask.IsCompleted) return;
        if (!replacementTask.IsCompletedSuccessfully)
        {
            if (replacementTask.IsFaulted) Log.ErrorOnce(replacementTask.Exception.ToString(), 6715331);
            RejectReplacement("RFE_WagonNoRoad"); return;
        }
        List<DriveLeg> suffix = replacementTask.Result;
        int join = replacementJoin;
        CancelRouteWorker();
        if (suspended)
        {
            Resume(suffix);
            return;
        }
        if (join <= leg)
        {
            earliestJoin = leg + 1;
            // Fast simulation speeds or a busy worker can overrun the first
            // junction. Give the next search more time before its join.
            replacementLead = Math.Min(6, replacementLead * 2);
            StartReplacement(); return;
        }
        if (suffix == null)
        {
            if (++replacementAttempts < 3 && join < trip.Length)
            {
                earliestJoin = join + 1;
                StartReplacement();
            }
            else RejectReplacement("RFE_WagonNoRoad");
            return;
        }
        var nextRoute = trip.Take(join).Concat(suffix).ToArray();
        var last = nextRoute[^1];
        var end = last.Step.To(last.From);
        if (!ValidateReplacement(suffix, end))
        {
            if (++replacementAttempts < 3) StartReplacement();
            else RejectReplacement("RFE_WagonNoRoad");
            return;
        }
        var newTiming = new DriveSchedule(nextRoute, Vehicle.Profile, Vehicle.Speed, schedule, leg, clock);
        if (!newTiming.Valid)
        {
            // If there would be an instantaneous brake at this junction,
            // keep driving and try a point further along the old path.
            if (join < trip.Length)
            {
                earliestJoin = join + 1;
                StartReplacement();
            }
            else earliestJoin = trip.Length + 1;
            // At the original final pose the old speed reaches zero anyway.
            // Park() will forward the requested destination if time runs out.
            return;
        }
        PayForDriving();
        var plan = new WagonForecast(nextRoute, newTiming, Vehicle.Range);
        if (!Affords(plan, leg))
        {
            RejectReplacement("RFE_WagonFuel"); return;
        }
        trip = nextRoute;
        schedule = newTiming;
        forecast = plan;
        revisedTimes = schedule.ExportTimes(); revisedSpeeds = schedule.ExportSpeeds();
        PersistDriveRoute(Map.Size.x);
        Vehicle.Destination = WagonRoad.Root(Vehicle, end);
        pendingDestination = IntVec3.Invalid;
        Reclaim();
    }

    private void Resume(List<DriveLeg> route)
    {
        if (route is { Count: 0 })
        {
            pendingDestination = IntVec3.Invalid;
            if (DockCurrent()) return;
        }
        if (route is not { Count: > 0 })
        {
            RejectReplacement("RFE_WagonNoRoad");
            return;
        }
        var last = route[^1];
        var end = last.Step.To(last.From);
        if (!ValidateReplacement(route, end)) { RejectReplacement("RFE_WagonNoRoad"); return; }
        PayForDriving();
        var timing = new DriveSchedule(route.ToArray(), Vehicle.Profile, Vehicle.Speed);
        if (!Affords(new(route, timing, Vehicle.Range), 0)) { RejectReplacement("RFE_WagonFuel"); return; }
        SetDriveRoute(route, Vehicle, Map.Size.x);
        Vehicle.Destination = WagonRoad.Root(Vehicle, end);
        pendingDestination = IntVec3.Invalid;
        stopping = automaticRecovery = recoveryParking = false;
        Reclaim();
    }

    private void AdvanceDrive()
    {
        previousClock = clock;
        if (!paysWhileDriving || Find.TickManager.TicksGame % 15 == 0) PayForDriving();
        if (suspended)
        {
            ProcessReplacement();
            if (!suspended || !Spawned) return;
            if (!stopping && !pendingDestination.IsValid && Find.TickManager.TicksGame >= retryAt)
            {
                retryAt = Find.TickManager.TicksGame + 240;
                pendingDestination = recoveryParking || !Vehicle.Destination.IsValid ? Position : Vehicle.Destination;
                automaticRecovery = true;
            }
            return;
        }
        if (!stopping && (ProcessClearing() || ProcessCharging())) return;
        if (stopping || brakeSpeed >= 0)
        {
            Brake();
            return;
        }
        ProcessReplacement();
        var w = Vehicle;
        if (!HasDriveLeg)
        {
            if (!DockCurrent()) Suspend();
            return;
        }
        double start = schedule.Start(leg);
        // Open doors shortly before the front of the vehicle reaches them.
        if (leg + 1 < trip.Length && schedule.End(leg) - clock < .6) ClearDrive(trip[leg + 1], true);
        if ((stalled > 0 || clock <= start + 1e-7 || Find.TickManager.TicksGame % 8 == 0 || clock + 1.0 / 60 >= schedule.End(leg)) && !ClearDrive(trip[leg], true, out bool obstruction))
        {
            if (obstruction) Brake();
            else stalled++;
            return;
        }
        stalled = 0;
        double stepTime = 1.0 / 60;
        if (clearingResumeSpeed >= 0)
        {
            double nominal = schedule.SpeedAt(leg, clock);
            double accelerated = clearingResumeSpeed + 1.8 / 60;
            if (nominal <= accelerated) clearingResumeSpeed = -1;
            else
            {
                stepTime *= (clearingResumeSpeed + accelerated) / (2 * nominal);
                clearingResumeSpeed = accelerated;
            }
        }
        double next = clock + stepTime;
        while (HasDriveLeg && next >= schedule.End(leg))
        {
            clock = schedule.End(leg);
            leg++;
            if (!HasDriveLeg)
            {
                if (!DockCurrent()) Suspend();
                return;
            }
            if (leg % 8 == 0) Reclaim();
            if (!ClearDrive(trip[leg], true, out bool blocked))
            {
                if (blocked) Brake();
                UpdateDrivePosition();
                return;
            }
        }
        clock = next;
        UpdateDrivePosition();
    }

    private void ResetCut()
    {
        cuttingTree = null;
        cuttingCell = IntVec3.Invalid;
        cuttingTicks = 0;
    }

    // Beside the last conduit before a long way without one, the wagon stops until it has enough for that way.
    // It asks its own battery and not the plan, so it also waits if the power has failed since the route was found.
    private bool ProcessCharging()
    {
        float limit = Vehicle.BatteryCapacity + Vehicle.Tank.Fuel - .01f;
        if (waitingFor > 0)
        {
            if (brakeSpeed != 0) { Brake(true); return true; }
            if (pendingDestination.IsValid)
            {
                waitingFor = 0;
                Suspend();
                return true;
            }
            if (Vehicle.Energy < Math.Min(limit, waitingFor)) return true;
            waitingFor = 0;
            clearingResumeSpeed = 0;
            brakeSpeed = -1;
            return false;
        }
        if (!HasDriveLeg || trip[leg].Watts <= 0 || brakeSpeed >= 0) return false;
        int last = schedule.LegAt(Math.Min(schedule.Duration, clock + schedule.SpeedAt(leg, clock) / 1.8 + .3));
        for (int i = leg + 1; i <= last; i++)
        {
            if (!forecast.StopsBefore(i, Vehicle.Energy, limit)) continue;
            PayForDriving();
            waitingFor = forecast.Enough(i, limit);
            Brake(true);
            return true;
        }
        return false;
    }

    private bool ProcessClearing()
    {
        if (cuttingCell.IsValid)
        {
            if (cuttingTree == null || !WagonClearing.Eligible(Vehicle, Map, cuttingTree) ||
                WagonRoad.Tile(Map, cuttingCell, Vehicle) != RouteGrid.Tree)
            {
                clearingResumeSpeed = Math.Max(0, brakeSpeed);
                brakeSpeed = -1;
                ResetCut();
                return false;
            }
            if (brakeSpeed != 0)
            {
                Brake(forClearing: true);
                return true;
            }
            if (++cuttingTicks < WagonClearing.WorkTicks(cuttingTree)) return true;
            var end = trip[^1].Step.To(trip[^1].From);
            var parking = GenAdj.OccupiedRect(WagonRoad.Root(Vehicle, end), WagonRoad.Rotation(end), Vehicle.def.size);
            WagonClearing.Cut(Vehicle, Map, cuttingTree, c => !parking.Contains(c));
            clearingResumeSpeed = 0;
            brakeSpeed = -1;
            ResetCut();
            return true;
        }
        if (!Vehicle.CanClear || !HasDriveLeg) return false;
        // Look ahead by the stopping time plus a small margin, using the
        // real swept bodies instead of the wagon's rounded anchor cell.
        double speed = schedule.SpeedAt(leg, clock);
        bool fullCheck = Find.TickManager.TicksGame >= nextTreeCheck;
        if (fullCheck) nextTreeCheck = Find.TickManager.TicksGame + 4;
        double until = Math.Min(schedule.Duration, clock + (fullCheck ? Math.Max(.6, speed / 1.8 + .3) : 1.0 / 60));
        var mask = new HashSet<StepCell>();
        for (double sample = clock;; sample = Math.Min(until, sample + .12))
        {
            int index = schedule.LegAt(sample);
            mask.Clear();
            WagonFreeDrive.Cover(mask, WagonFreeDrive.At(trip[index], Vehicle.Profile, schedule.Distance(index, sample)),
                Vehicle.Profile, trip[index]);
            foreach (var c in mask)
            {
                var cell = new IntVec3(c.X, 0, c.Z);
                if (!cell.InBounds(Map) || cell.GetPlant(Map) is not { } tree ||
                    !WagonClearing.Eligible(Vehicle, Map, tree) || WagonRoad.Tile(Map, cell, Vehicle) != RouteGrid.Tree) continue;
                cuttingTree = tree;
                cuttingCell = cell;
                cuttingTicks = 0;
                Brake(forClearing: true);
                return true;
            }
            if (sample >= until) break;
        }
        return false;
    }

    private void Suspend()
    {
        CancelRouteWorker();
        suspended = true;
        brakeSpeed = -1;
        retryAt = Find.TickManager.TicksGame + 60;
        if (stopping) pendingDestination = IntVec3.Invalid;
        Reclaim();
    }

    // Deceleration is measured in world-space distance along the trajectory.
    // An unexpected obstacle immediately adjacent to the body may require
    // an emergency halt; the exact resulting pose remains owned by the mover.
    private void Brake(bool forClearing = false)
    {
        if (!HasDriveLeg) { if (!DockCurrent()) Suspend(); return; }
        double nominal = schedule.SpeedAt(leg, clock);
        if (brakeSpeed < 0) brakeSpeed = clearingResumeSpeed < 0 ? nominal : Math.Min(nominal, clearingResumeSpeed);
        clearingResumeSpeed = -1;
        double nextSpeed = Math.Max(0, brakeSpeed - 1.8 / 60);
        if (nextSpeed > .015 && nominal > .015)
        {
            double nextClock = Math.Min(schedule.Duration, clock + Math.Min(1.0 / 60,
                (brakeSpeed + nextSpeed) / (2 * nominal * 60)));
            int nextLeg = schedule.LegAt(nextClock);
            var bodies = WagonFreeDrive.At(trip[nextLeg], Vehicle.Profile, schedule.Distance(nextLeg, nextClock));
            var mask = new HashSet<StepCell>();
            WagonFreeDrive.Cover(mask, bodies, Vehicle.Profile, trip[nextLeg]);
            if (mask.All(c => WagonRoad.Tile(Map, new IntVec3(c.X, 0, c.Z), Vehicle) is not (RouteGrid.Blocked or RouteGrid.Tree) &&
                Map.GetComponent<WagonFleet>().Moving.All(m => m == this || !m.Claimed.Contains(new IntVec3(c.X, 0, c.Z)))))
            {
                clock = nextClock;
                leg = nextLeg;
                brakeSpeed = nextSpeed;
                UpdateDrivePosition();
                return;
            }
        }
        if (forClearing) { brakeSpeed = 0; return; }
        if (!DockCurrent()) Suspend();
    }

    private void UpdateDrivePosition()
    {
        if (!Spawned || Vehicle == null) return;
        var centre = VisualCentre(false);
        var cell = IntVec3.FromVector3(centre);
        if (cell.InBounds(Map) && cell != Position) Position = cell;
    }

    private double UnusedDriveCost()
    {
        if (trip == null || leg >= trip.Length) return 0;
        double remaining = trip[leg].Cost * (1 - schedule.Distance(leg, clock) / trip[leg].Step.Length);
        for (int i = leg + 1; i < trip.Length; i++) remaining += trip[i].Cost;
        return remaining;
    }

    internal void Advance()
    {
        if (wait > 0)
        {
            if (Continuous) ProcessReplacement();
            wait--; return;
        }
        if (Continuous) { AdvanceDrive(); return; }
        var p = Here;
        var w = Vehicle;
        var m = Step;
        if (stopping && elapsed == 0 && WagonRoad.Available(Map, w, p)) { Park(p); return; }
        if (m == null)
        {
            if (WagonRoad.Available(Map, w, p)) Park(p);
            else Blocked(p);
            return;
        }
        if ((elapsed == 0 || elapsed % 12 == 0 || elapsed + 1 >= time[leg]) && !Clear(p, m)) { Blocked(p); return; }
        stalled = 0;
        if (++elapsed >= time[leg])
        {
            elapsed = 0; leg++;
            Position = WagonRoad.Cell(Here.Head);
            if (leg % 8 == 0) Reclaim();
        }
    }

    private void Blocked(Pose p)
    {
        if (++stalled % 120 != 0) return;
        if (WagonRoad.Available(Map, Vehicle, p)) { Park(p); return; }
        var g = WagonRoad.Snapshot(Map, Vehicle, this);
        var car = Vehicle.Profile;
        var search = new RouteSearch(g, car, p, q => q != p && WagonRoad.Available(Map, Vehicle, q), _ => 0);
        search.Advance(1200);
        if (search.Result is { Count: > 0 } best)
        {
            prepaid = prepaidCharge = 0; SetRoute(best, Vehicle, Map.Size.x); Reclaim();
        }
    }

    private void Park(Pose p)
    {
        var map = Map;
        var w = Vehicle;
        var queuedDestination = pendingDestination;
        CancelRouteWorker();
        bool selected = Find.Selector.IsSelected(this);
        var cargo = Items.ToArray();
        if (Continuous) PayForDriving();
        else if (prepaid > 0 && leg < time.Count)
        {
            int unused = time.Skip(leg).Sum() - elapsed;
            if (unused > 0) Return(prepaid * unused / time.Sum());
        }
        hold.Remove(w);
        w.Destination = IntVec3.Invalid; w.Status = "";
        GenSpawn.Spawn(w, WagonRoad.Root(w, p), map, WagonRoad.Rotation(p));
        foreach (var item in cargo)
        {
            var open = w.AllSlotCellsList().First(c => c.GetItemCount(map) < c.GetMaxItemsAllowedInCell(map));
            GenSpawn.Spawn(item, open, map);
        }
        Destroy();
        if (queuedDestination.IsValid) w.Fleet.Order(w, queuedDestination);
        if (selected && Find.CurrentMap == map) Find.Selector.Select(w, false, false);
    }
    public override string LabelNoCount => Vehicle?.LabelNoCount ?? base.LabelNoCount;
    public override string GetInspectString() => Vehicle is { Network: true } wagon ? State + "\n" + wagon.BatteryLine(Charging || wagon.PowerSource != null) : State;
    private string State => waitingFor > 0 && !pendingDestination.IsValid ? Vehicle.WaitingText(waitingFor) : cuttingCell.IsValid ? "RFE_WagonCutting".Translate(cuttingCell) :
        pendingDestination.IsValid ? "RFE_WagonRetargeting".Translate(pendingDestination) :
        suspended ? "RFE_WagonStoppedInTransit".Translate() :
        stopping ? "RFE_WagonHalting".Translate() :
        "RFE_WagonTravelling".Translate(Vehicle.Destination, leg, Continuous ? driveMoves.Count : moves.Count);
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (Vehicle?.Faction != Faction.OfPlayer) yield break;
        yield return WagonCommands.OpenCommand(Vehicle);
        if (Vehicle.Level(Module.Clearing) > 0) yield return WagonCommands.ClearCommand(Vehicle);
        yield return new Command_Action
        {
            defaultLabel = "RFE_WagonRetarget".Translate(),
            defaultDesc = "RFE_WagonRetargetDesc".Translate(),
            icon = Vehicle.def.uiIcon,
            action = () => WagonCommands.ChooseDestination(Vehicle)
        };
        if (stopping && !pendingDestination.IsValid) yield break;
        yield return new Command_Action
        {
            defaultLabel = "RFE_WagonHalt".Translate(),
            defaultDesc = "RFE_WagonHaltHelp".Translate(),
            icon = TexCommand.ClearPrioritizedWork,
            action = StopTravel
        };
    }
    private Vector3 VisualCentre(bool render = true)
    {
        if (!Spawned || Vehicle == null || Continuous && schedule == null) return base.DrawPos;
        var a = DriveBody(0, out _, render).Centre;
        if (Vehicle.Profile.Flex) a = (a + DriveBody(Vehicle.Profile.Length - 1, out _, render).Centre) * .5;
        return new Vector3((float)a.X + .5f, AltitudeLayer.Building.AltitudeFor(), (float)a.Z + .5f);
    }
    public override Vector3 DrawPos => VisualCentre();
    public override Vector2 DrawSize => Vehicle == null ? base.DrawSize : new Vector2(Vehicle.Profile.Length + 1, Vehicle.Profile.Length + 1);
    internal (Vector3 centre, Vector2 size) VisualBounds()
    {
        var car = Vehicle.Profile;
        double minX = double.MaxValue, minZ = double.MaxValue, maxX = double.MinValue, maxZ = double.MinValue;
        for (int i = 0; i < (car.Flex ? car.Length : 1); i++)
        {
            var b = DriveBody(i, out _);
            double x = car.Flex ? .5 : Math.Abs(Math.Cos(b.Angle)) * car.HalfLength + Math.Abs(Math.Sin(b.Angle)) * car.HalfWidth;
            double z = car.Flex ? .5 : Math.Abs(Math.Sin(b.Angle)) * car.HalfLength + Math.Abs(Math.Cos(b.Angle)) * car.HalfWidth;
            minX = Math.Min(minX, b.Centre.X + .5 - x); maxX = Math.Max(maxX, b.Centre.X + .5 + x);
            minZ = Math.Min(minZ, b.Centre.Z + .5 - z); maxZ = Math.Max(maxZ, b.Centre.Z + .5 + z);
        }
        return (new Vector3((float)((minX + maxX) * .5), AltitudeLayer.Building.AltitudeFor(), (float)((minZ + maxZ) * .5)),
            new Vector2((float)(maxX - minX), (float)(maxZ - minZ)));
    }
    public override CellRect? CustomRectForSelector
    {
        get
        {
            if (!Spawned || Vehicle == null || Continuous && schedule == null) return null;
            var (c, s) = VisualBounds();
            return CellRect.FromLimits((int)Math.Floor(c.x - s.x / 2), (int)Math.Floor(c.z - s.y / 2),
                (int)Math.Floor(c.x + s.x / 2), (int)Math.Floor(c.z + s.y / 2));
        }
    }
    internal bool HitByClick(Vector3 click)
    {
        if (!Spawned || Vehicle == null || !ThingSelectionUtility.SelectableByMapClick(this)) return false;
        var car = Vehicle.Profile;
        var point = new Point2(click.x - .5, click.z - .5);
        for (int i = 0; i < (car.Flex ? car.Length : 1); i++)
        {
            var b = DriveBody(i, out _);
            var d = point - b.Centre;
            var axis = Point2.Axis(b.Angle);
            if (Math.Abs(DriveGeometry.Dot(d, axis)) < (car.Flex ? .55 : car.HalfLength + .12)
                && Math.Abs(DriveGeometry.Cross(d, axis)) < (car.Flex ? .55 : car.HalfWidth + .12)) return true;
        }
        return false;
    }
    protected override void DrawAt(Vector3 loc, bool flip = false) => WagonArt.Moving(this);
    public override void DrawExtraSelectionOverlays()
    {
        base.DrawExtraSelectionOverlays();
        if (Continuous)
        {
            for (int i = leg; i < trip.Length; i++)
            {
                var s = trip[i]; var previous = DriveGeometry.Centre(s.From, Vehicle.Profile);
                for (int j = 1; j <= 12; j++)
                {
                    var m = s.Step.Sample(s.Step.Length * j / 12).Centre + s.From.Head;
                    if (Vehicle.Profile.Flex) m = (m + s.Step.Sample(s.Step.Length * j / 12, Vehicle.Profile.Length - 1).Centre + s.From.Head) * .5;
                    GenDraw.DrawLineBetween(new Vector3((float)previous.X + .5f, 0, (float)previous.Z + .5f), new Vector3((float)m.X + .5f, 0, (float)m.Z + .5f));
                    previous = m;
                }
            }
            return;
        }
        for (int i = leg; i < poses.Count - 1; i++)
            GenDraw.DrawLineBetween(WagonRoad.Cell(Pose.Decode(poses[i], Map.Size.x).Head).ToVector3Shifted(), WagonRoad.Cell(Pose.Decode(poses[i + 1], Map.Size.x).Head).ToVector3Shifted());
    }
}
