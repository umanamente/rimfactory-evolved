using System.Reflection;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>
    /// The only way out of a walled station leads over a trap. The trap is set to spring under anyone of the
    /// colony, because the usual chance of 0.5% per step would make the result random.
    /// </summary>
    private void DronesOverTraps()
    {
        const int pile = 20;
        var chance = typeof(Building_Trap).GetMethod("SpringChance", BindingFlags.Instance | BindingFlags.NonPublic);
        var gap = At(-2, 0);
        var colonist = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        PawnComponentsUtility.AddComponentsForSpawn(colonist);
        var enemy = Find.FactionManager.RandomEnemyFaction();
        var station = (Building_DroneStation)Place("PRF_MiniHelper", At(0, 0));
        foreach (var work in station.GetWorkSettings.Keys.ToArray())
            station.GetWorkSettings[work] = work == WorkTypeDefOf.Hauling;
        station.CompRefuelable.Refuel(station.CompRefuelable.Props.fuelCapacity);
        foreach (var cell in CellRect.CenteredOn(At(0, 0), 2).EdgeCells)
            if (cell != gap) Place("Wall", cell);
        var stock = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(stock);
        stock.settings.filter.SetDisallowAll();
        stock.settings.filter.SetAllow(ThingDefOf.Gold, true);
        stock.settings.Priority = StoragePriority.Critical;
        stock.AddCell(At(-3, 3));

        Pawn_Drone[] Flying() => map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().ToArray();
        Thing[] Delivered() => At(-3, 3).GetThingList(map).Where(t => t.def == ThingDefOf.Gold).ToArray();

        foreach (var (name, owner, remove) in new[]
                 {
                     ("TrapSpike", Faction.OfPlayer, false), ("TrapIED_HighExplosive", Faction.OfPlayer, false),
                     ("TrapSpike", enemy, false), ("TrapSpike", Faction.OfPlayer, true)
                 })
        {
            var stage = $"{name}, {(owner == enemy ? "enemy" : "own")}{(remove ? ", taken away" : "")}";
            int end = Find.TickManager.TicksGame + 2000;
            var trap = (Building_Trap)Place(name, gap);
            if (owner == enemy) trap.SetFaction(enemy);
            float usual = trap.def.GetStatValueAbstract(StatDefOf.TrapSpringChance, trap.Stuff);
            trap.def.SetStatBaseValue(StatDefOf.TrapSpringChance, 1000);
            try
            {
                Check((float)chance.Invoke(trap, [colonist]) == 1f, $"The trap would spring under a colonist: {stage}");
                var gold = ThingMaker.MakeThing(ThingDefOf.Gold);
                gold.stackCount = pile;
                GenSpawn.Spawn(gold, At(-3, -3), map);
                gold.SetForbidden(false, false);

                bool ordered = false, over = false;
                while (Find.TickManager.TicksGame < end)
                {
                    Advance(1);
                    var drones = Flying();
                    over |= trap.Spawned && drones.Any(d => d.Position == gap);
                    if (!remove || ordered || drones.Length == 0) continue;
                    ordered = true;
                    map.designationManager.AddDesignation(new Designation(trap, DesignationDefOf.Uninstall));
                    drones[0].jobs.StartJob(JobMaker.MakeJob(JobDefOf.Uninstall, trap), JobCondition.InterruptForced);
                }

                Check(over, $"A drone was over the trap: {stage}");
                Check(!trap.Destroyed && (remove ? trap.ParentHolder is MinifiedThing : trap.Spawned),
                    $"The trap did not spring: {stage}");
                Check(Delivered().Sum(t => t.stackCount) == pile, $"The gold is delivered: {stage}");
                Check(Flying().Length == 0 && station.CompRefuelable.Fuel == station.CompRefuelable.Props.fuelCapacity,
                    $"No drone is lost: {stage}");
            }
            finally
            {
                trap.def.SetStatBaseValue(StatDefOf.TrapSpringChance, usual);
            }
            foreach (var item in Delivered()) item.Destroy();
            if (trap.Spawned) trap.DeSpawn();
        }
        colonist.Discard(true);
    }
}
