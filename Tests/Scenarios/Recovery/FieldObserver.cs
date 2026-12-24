using HarmonyLib;
using ProjectRimFactory;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;
using Dock = ProjectRimFactory.Drones.Building_WorkGiverDroneStation;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class RecoveryRun
    {
        internal static RecoveryRun Observer;
        private static bool installed;
        private readonly List<Dock> stations = [];
        private readonly List<Plant> oaks = [];
        private readonly Dictionary<int, int> started = [], worked = [], cut = [], ordered = [];
        private readonly HashSet<int> seenJobs = [];
        private int slices, emptyProbes, waits, admissions, launches, cacheSlices, lastAdmission = -1;
        private int sowStarted = -1;
        private string observerError;
        private IEnumerable<Pawn_Drone> Drones => Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>()
            .Where(p => p.BaseStation is Dock dock && stations.Contains(dock));

        private void Watch()
        {
            if (!installed)
            {
                var h = new Harmony("umanamente.rfe.machinetests.field");
                void After(Type type, string method, string observer) => h.Patch(AccessTools.DeclaredMethod(type, method),
                    postfix: new HarmonyMethod(typeof(RecoveryRun), observer));
                After(typeof(Dock), "ProbeFinished", nameof(Probe));
                After(typeof(Dock), "ProbeReadiness", nameof(Ready));
                After(typeof(Dock), "TryAdmitLaunch", nameof(Admission));
                After(typeof(Dock), "FindDroneJob", nameof(Launch));
                var assembly = typeof(Dock).Assembly;
                After(assembly.GetType("ProjectRimFactory.Drones.DroneGrowerSearch", true), "Advance", nameof(Slice));
                After(assembly.GetType("ProjectRimFactory.Common.PauseCacheQueue", true), "RunSlice", nameof(PausedSlice));
                h.Patch(AccessTools.Method(typeof(Plant), nameof(Plant.PlantCollected)),
                    prefix: new HarmonyMethod(typeof(RecoveryRun), nameof(Collected)));
                installed = true;
            }
            Observer = this;
        }

        // These hooks only record events. Never supply a job or change a search result.
        private static void Probe(Dock __instance, bool empty)
        {
            if (!empty || Observer is not { } o || !o.stations.Contains(__instance)) return;
            o.emptyProbes++;
            o.Note($"empty dock={__instance.ThingID}");
        }

        private static void Ready(Dock __instance, object __result)
        {
            if (Observer is not { } o || !o.stations.Contains(__instance) || __result.ToString() != "Exhausted") return;
            o.waits++;
            o.Note($"retry waiting dock={__instance.ThingID}");
        }

        private static void Admission(Dock __instance, bool __result)
        {
            if (!__result || Observer is not { } o || !o.stations.Contains(__instance)) return;
            if (o.lastAdmission == o.Tick) o.observerError = "More than one launch admitted per tick";
            o.lastAdmission = o.Tick;
            o.admissions++;
            o.Note($"admitted dock={__instance.ThingID}");
        }

        private static void Launch(Dock __instance, Pawn pawn, bool launching, Job __result)
        {
            if (Observer is not { } o || !o.stations.Contains(__instance) || __result == null) return;
            if (launching) o.launches++;
            o.Note($"{(launching ? "launch" : "active")} dock={__instance.ThingID} drone={pawn.ThingID} job={__result}");
        }

        private static void Slice(Dock ___station, bool sowing)
        {
            if (Observer is not { } o || !o.stations.Contains(___station)) return;
            o.slices++;
            if (o.slices <= 4 || o.slices % 100 == 0)
                o.Note($"search slice {o.slices} dock={___station.ThingID} sow={sowing}");
        }

        private static void PausedSlice()
        {
            if (Observer is { } o) o.cacheSlices++;
        }

        private static void Collected(Plant __instance, Pawn by, PlantDestructionMode plantDestructionMode)
        {
            if (Observer is not { } o || !o.oaks.Contains(__instance)) return;
            int id = __instance.thingIDNumber;
            if (by is not Pawn_Drone drone || drone.BaseStation is not Dock dock || !o.stations.Contains(dock) ||
                plantDestructionMode != PlantDestructionMode.Cut || !o.cut.TryAdd(id, o.Age))
                o.observerError = $"Invalid or duplicate collection of {__instance.ThingID}";
            o.Note($"collection {__instance.ThingID} by={by?.ThingID} mode={plantDestructionMode} age={o.Age - o.ordered[id]}");
        }

        private void ObserveField()
        {
            Require(observerError == null, observerError);
            Require(stations.All(s => s.Spawned && s.GetComp<CompPowerTrader>().PowerOn), "Station lost power");
            var owners = new HashSet<int>();
            foreach (var d in Drones)
            {
                if (d.CurJob is not { } job) continue;
                if (seenJobs.Add(job.loadID)) Note($"start drone={d.ThingID} job={job}");
                if (issue == Recovery.Cargo && job.def == JobDefOf.Sow && job.targetA.Cell == plot.Cells.Single())
                {
                    Require(plot.allowSow && Age >= 3920, "Sowing started before permission");
                    if (sowStarted < 0) sowStarted = Age;
                }
                if (job.targetA.Thing is not Plant tree || !oaks.Contains(tree) || tree.Destroyed) continue;
                int id = tree.thingIDNumber;
                Require(owners.Add(id), $"Two drones assigned to {tree.ThingID}");
                Require(Map.reservationManager.ReservedBy(tree, d, job), $"Unclaimed tree {tree.ThingID}");
                if (started.TryAdd(id, Age)) Note($"claimed {tree.ThingID} age={Age - ordered[id]} by={d.ThingID}");
                if (d.jobs.curDriver is JobDriver_PlantWork driver && ReadMember<float>(driver, "workDone") > 0 &&
                    worked.TryAdd(id, Age)) Note($"work {tree.ThingID} by={d.ThingID}");
            }
            foreach (var tree in oaks)
            {
                Require(Map.reservationManager.ReservationsReadOnly.Count(r => r.Target.Thing == tree) <= 1,
                    $"Duplicate claim on {tree.ThingID}");
                if (tree.Destroyed) Require(cut.ContainsKey(tree.thingIDNumber), $"Tree vanished without cutting: {tree.ThingID}");
            }
            if (issue == Recovery.Cargo) ObserveCargo();
        }

        private void PauseIndex()
        {
            Find.TickManager.Pause();
            var game = Current.Game.GetComponent<PRFGameComponent>();
            int tick = Tick;
            for (int i = 0; i < 120; i++) game.GameComponentUpdate();
            Mark("pause", Tick == tick && cacheSlices > 0 && launches == 0 && cut.Count == 0,
                $"Paused index ran {cacheSlices} slices without advancing tick {tick} or launching drones");
        }
    }
}
