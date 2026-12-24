using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class DroneTests
{
    private string droneEntryId;
    private string controlEntryId;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref droneEntryId, "droneEntryId");
        Scribe_Values.Look(ref controlEntryId, "controlEntryId");
    }

    private static Pawn MakeDrone(Thing station, Map map)
    {
        var method = station.GetType().BaseType.BaseType.GetMethod("MakeDrone", BindingFlags.NonPublic | BindingFlags.Instance);
        if (method == null) throw new InvalidOperationException("Missing MakeDrone");
        var drone = (Pawn)method.Invoke(station, null);
        GenSpawn.Spawn(drone, map.Center + IntVec3.East * 5, map);
        return drone;
    }

    private void Battle(Map map)
    {
        var station = Station(map);
        var settings = (Dictionary<WorkTypeDef, bool>)station.GetType().GetProperty("GetWorkSettings").GetValue(station);
        foreach (var key in settings.Keys.ToArray()) settings[key] = false;

        var drone = MakeDrone(station, map);
        var log = new BattleLogEntry_ExplosionImpact(null, drone, null, null, DamageDefOf.Flame);
        Find.BattleLog.Add(log);
        var result = drone.TakeDamage(new DamageInfo(DamageDefOf.Flame, 2f));
        result.AssociateWithLog(log);
        droneEntryId = log.GetUniqueLoadID();
        Check(drone.Spawned && result.totalDamageDealt > 0 && Find.BattleLog.IsEntryActive(log)
            && Find.BattleLog.AnyEntryConcerns(drone), "drone survives actual damage and has an active battle log entry");
        Report($"drone {drone.GetUniqueLoadID()} damage={result.totalDamageDealt} entry={droneEntryId}");

        // Preserve a separate ordinary pawn entry through destruction and both saves.
        var human = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(human, map.Center + IntVec3.West * 5, map);
        var control = new BattleLogEntry_ExplosionImpact(null, human, null, null, DamageDefOf.Flame);
        Find.BattleLog.Add(control);
        human.TakeDamage(new DamageInfo(DamageDefOf.Flame, 2f)).AssociateWithLog(control);
        controlEntryId = control.GetUniqueLoadID();

        drone.jobs.StartJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("PRFDrone_ReturnToStation"), station),
            JobCondition.InterruptForced);
        int elapsed;
        for (elapsed = 0; elapsed < 1200 && !drone.Destroyed; elapsed++) Find.TickManager.DoSingleTick();
        Check(drone.Destroyed && !drone.Spawned, $"returned and destroyed +{elapsed}");
        Check(Find.BattleLog.IsEntryActive(control), "human combat log survives");
        bool stale = Find.BattleLog.AnyEntryConcerns(drone) || Find.BattleLog.IsEntryActive(log);
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "drone-id.txt"), drone.GetUniqueLoadID());
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "control-id.txt"), controlEntryId);
        GameDataSaveLoader.SaveGame("autostart");
        Check(!stale, "battle log no longer references returned drone");
    }

    private void LoadLog()
    {
        var entries = Find.BattleLog.Battles.SelectMany(b => b.Entries).ToArray();
        Report($"cold load entries={entries.Length} concerns={string.Join(",", entries.SelectMany(e => e.GetConcerns()).Select(c => c.GetUniqueLoadID()))}");
        bool humanEntryPreserved = entries.Any(e => e.GetUniqueLoadID() == controlEntryId &&
            e.GetConcerns().Any(c => c is Pawn pawn && pawn.RaceProps.Humanlike));
        bool droneEntryRemoved = !string.IsNullOrEmpty(droneEntryId) &&
            entries.All(e => e.GetUniqueLoadID() != droneEntryId);
        GameDataSaveLoader.SaveGame("resaved");
        Check(humanEntryPreserved, "human combat log survives cold load");
        Check(droneEntryRemoved, "returned drone entry is absent after cold load");
    }
}
