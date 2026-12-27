using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Wagons;

// The vanilla construction delivery driver owns the material reservation,
// en-route quantity, blueprint-to-frame conversion and final deposit.
// Only the source and target selection are restricted to this wagon.
public sealed class JobDriver_WagonDroneDelivery : JobDriver_HaulToContainer
{
    private Wagon Dock => (pawn as Pawn_Drone)?.WagonStation;
    private bool ValidTarget => job.targetB.Thing is (Blueprint_Build or Frame) &&
        job.targetB.Thing.Faction == pawn.Faction;
    private bool ValidSource
    {
        get
        {
            var item = job.targetA.Thing;
            return item != null && (pawn.carryTracker.CarriedThing == item ||
                Dock is { Spawned: true } wagon && item.Spawned &&
                item.Map == wagon.Map && wagon.Cargo.Contains(item));
        }
    }
    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (!ValidSource || !ValidTarget || job.targetB.Thing is not IHaulEnroute destination) return false;
        int space = destination.GetSpaceRemainingWithEnroute(ThingToCarry.def, pawn);
        job.count = System.Math.Min(job.count, System.Math.Min(space, ThingToCarry.stackCount));
        return job.count > 0 && base.TryMakePreToilReservations(errorOnFailed);
    }
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Dock is not { Spawned: true } || Dock.Map != pawn.Map || !ValidSource || !ValidTarget);
        foreach (var toil in base.MakeNewToils()) yield return toil;
    }
}

// The game's own cutting, with its speed, yield and stump. It stops when the
// building site that needs the space is cancelled.
public sealed class JobDriver_WagonDroneClearing : JobDriver_PlantCut
{
    public override string GetReport() => ReportStringProcessed(JobDefOf.CutPlant.reportString);
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => job.targetB.Thing is not { Spawned: true });
        foreach (var toil in base.MakeNewToils()) yield return toil;
    }
}

public sealed class JobDriver_WagonDroneReturn : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => pawn is not Pawn_Drone { WagonStation: { Spawned: true } wagon } ||
            wagon.Map != pawn.Map || job.targetA.Thing != wagon);
        // A parked wagon is pass-through-only; touchdown is at an accessible
        // neighbouring cell rather than an impossible OnCell reservation.
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        var dock = ToilMaker.MakeToil("DockWagonDrone");
        dock.initAction = () =>
        {
            var drone = (Pawn_Drone)pawn;
            drone.WagonStation?.DockDrone(drone);
        };
        dock.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return dock;
    }
}
