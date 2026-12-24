using ProjectRimFactory.Common;
using ProjectRimFactory.Wagons;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

public sealed class DroneFlightWorker : PawnRenderNodeWorker
{
    private static readonly int Steps = Shader.PropertyToID("_FlightSteps");
    private static readonly int History = Shader.PropertyToID("_FlightHistory");
    private static readonly int Carrier = Shader.PropertyToID("_Carrier");
    private static readonly int Lift = Shader.PropertyToID("_Lift");
    private static readonly int ReturnProgress = Shader.PropertyToID("_ReturnProgress");
    private static readonly int ShadowAltitude = Shader.PropertyToID("_ShadowAltitude");
    private static readonly int Launch = Shader.PropertyToID("_Launch");

    public override MaterialPropertyBlock GetMaterialPropertyBlock(PawnRenderNode node, Material material, PawnDrawParms parms)
    {
        var block = base.GetMaterialPropertyBlock(node, material, parms);
        if (block == null || parms.Portrait || parms.Statue || parms.pawn is not Pawn_Drone { Spawned: true } drone)
            return block;

        // Only observe visible bodies, on the main draw pass. The worker is shared.
        ref var state = ref drone.Flight;
        var item = drone.carryTracker?.CarriedThing;
        var station = drone.BaseStation;
        var path = drone.pather;
        int tick = Find.TickManager.TicksGame;
        bool returning = drone.CurJobDef == PRFDefOf.PRFDrone_ReturnToStation || drone.CurJobDef == WagonDefs.RFE_WagonDroneReturn;
        if (state.LastSeen != tick)
        {
            if (path is { MovingNow: true, curPath: { NodesLeftCount: > 0 } } && path.nextCell.IsValid)
            {
                var delta = path.nextCell - drone.Position;
                var route = path.curPath;
                state.Observe(tick, delta.x, delta.z, path.nextCell == route.LastNode, path.nextCellCostLeft);

                // NodesLeftCount includes the step in progress. Follow the
                // existing route around walls without scanning cells or drones.
                if (returning && station is { DockKind: DroneDockKind.Cultivator, DockReady: true } &&
                    HatchApproach.InRange(route.NodesLeftCount, path.MovePercentage) &&
                    route.LastNode == station.Position)
                    station.NotifyApproach(tick, path.nextCellCostLeft);
            }
            else
                state.Observe(tick, 0, 0, false, 0f);
        }

        // The renderer clears its own property block after every submission.
        if (item != null && !parms.flags.FlagSet(PawnRenderFlags.Invisible))
        {
            drone.Cargo ??= new DroneCargo();
            drone.Cargo.Apply(drone, item, tick, block);
        }
        else
            drone.Cargo = null;
        state.ObserveCargo(tick, drone.Cargo is { Drawn: true } cargo ? cargo.Height : 0f);
        bool direct = returning && state.CargoChange <= 0 &&
            (station is { DockKind: not DroneDockKind.None } || drone.WagonStation != null);
        if (state.CargoChange != 0 || direct)
        {
            // Use the actual step even while Flight.Current is braking. The
            // renderer's spring-smoothed position can lag behind by a cell.
            var cell = drone.Position;
            var next = path != null && path.nextCell.IsValid && (!direct || path.MovingNow) ? path.nextCell : cell;
            block.SetVector(Carrier, new Vector4(cell.x, cell.z, next.x, next.z));
            float progress = path?.MovePercentage ?? 0f;
            if (state.CargoChange != 0)
                block.SetVector(Lift, new Vector4(state.CargoChange, progress, state.CargoHeight,
                    drone.Cargo?.Rotation ?? 0f));
            if (direct) block.SetFloat(ReturnProgress, progress);
        }
        block.SetFloat(ShadowAltitude, AltitudeLayer.Shadows.AltitudeFor());
        if (state.LaunchTick is int wagonLaunch && drone.WagonStation is { Spawned: true } wagon &&
            state.CargoChange == 0 && !returning)
        {
            var origin = wagon.DrawPos;
            block.SetVector(Launch, new Vector4(origin.x, origin.z, wagonLaunch + 1, 1));
        }
        if (state.LaunchTick is int launch && station is { DockReady: true }
            && state.CargoChange == 0 && !returning)
        {
            if (station.DockKind == DroneDockKind.Cultivator)
            {
                // During lift-off the dock takes the place of the step vector.
                // The shader rejoins the moving pawn by tick 13.
                if (tick - launch < 14)
                {
                    var cell = station.Position;
                    block.SetVector(Launch, new Vector4(cell.x + .5f, cell.z + .5f, launch + 1,
                        -station.def.graphicData.drawSize.x));
                    block.SetVector(History, new Vector4(state.Current.X, state.Current.Z, state.Changed, state.PreviousChange));
                    return block;
                }
            }
            else
            {
                var origin = station.DrawPos;
                block.SetVector(Launch, new Vector4(origin.x, origin.z, launch + 1,
                    station.DockKind == DroneDockKind.Column ? 2 : 1));
            }
        }
        block.SetVector(Steps, new Vector4(state.Current.X, state.Current.Z, state.Previous.X, state.Previous.Z));
        block.SetVector(History, new Vector4(state.Earlier.X, state.Earlier.Z, state.Changed, state.PreviousChange));
        return block;
    }
}
