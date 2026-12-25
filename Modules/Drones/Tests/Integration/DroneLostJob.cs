using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>
    /// A save keeps the work of a drone by the name of its JobDef. Without the mod that added it, the drone
    /// loads with a job that has neither a def nor a driver, and the game ends that job with an error.
    /// </summary>
    private void DroneLostJob()
    {
        const int pile = 20;
        var station = (Building_DroneStation)Place("PRF_MiniHelper", At(0, 0));
        foreach (var work in station.GetWorkSettings.Keys.ToArray())
            station.GetWorkSettings[work] = work == WorkTypeDefOf.Hauling;
        station.CompRefuelable.Refuel(station.CompRefuelable.Props.fuelCapacity);
        var stock = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(stock);
        stock.settings.filter.SetDisallowAll();
        stock.settings.filter.SetAllow(ThingDefOf.Gold, true);
        stock.settings.Priority = StoragePriority.Critical;
        stock.AddCell(At(3, 3));

        Pawn_Drone Flying() => map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().SingleOrDefault();
        int Gold() => map.listerThings.ThingsOfDef(ThingDefOf.Gold).Sum(t => t.stackCount) +
            (Flying()?.carryTracker.CarriedThing?.stackCount ?? 0);
        bool Delivered() => At(3, 3).GetThingList(map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount) == pile;

        foreach (var (stage, carrying, lost) in new[]
                 { ("on the way to the item", false, true), ("with the item in hand", true, true), ("after a pathing error", false, false) })
        {
            int end = Find.TickManager.TicksGame + 2000;
            var gold = ThingMaker.MakeThing(ThingDefOf.Gold);
            gold.stackCount = pile;
            GenSpawn.Spawn(gold, At(-3, -3), map);
            gold.SetForbidden(false, false);
            for (int i = 0; i < 1000 && !(Flying() is { } d && d.CurJobDef == JobDefOf.HaulToCell &&
                d.carryTracker.CarriedThing != null == carrying && d.pather.Moving); i++) Advance(1);
            var drone = Flying();
            Check(drone?.CurJobDef == JobDefOf.HaulToCell && drone.IsCarrying() == carrying, $"A drone hauls, {stage}");

            if (lost)
            {
                drone.jobs.curJob.def = null;
                drone.jobs.curDriver = null;
            }
            drone.jobs.EndCurrentJob(lost ? JobCondition.Errored : JobCondition.ErroredPather);
            Check(drone.jobs.curJob is null or { def: not null }, $"The broken job is gone, {stage}");
            Check(Gold() == pile, $"All {pile} gold are still there, {stage}: {Gold()}");
            Check(!map.reservationManager.ReservationsReadOnly.Any(r => r.Claimant == drone && r.Job != drone.CurJob),
                $"No reservation of the broken job is left, {stage}");

            Advance(end - Find.TickManager.TicksGame);
            Check(Delivered(), $"The gold is delivered afterwards, {stage}");
            Check(Flying() == null, $"The drone is back in its station, {stage}");
            foreach (var item in At(3, 3).GetThingList(map).Where(t => t.def == ThingDefOf.Gold).ToArray()) item.Destroy();
        }
    }
}
