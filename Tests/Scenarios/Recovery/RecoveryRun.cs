using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class RecoveryMap
{
    static RecoveryMap()
    {
        if (!GenCommandLine.CommandLineArgPassed("rfe-recovery") ||
            !GenCommandLine.CommandLineArgPassed("rfe-machine-tests") ||
            !GenCommandLine.CommandLineArgPassed("quicktest") ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out _) ||
            !GenCommandLine.TryGetCommandLineArg("rfe-run", out _)) return;
        new Harmony("umanamente.rfe.machinetests.map").Patch(
            AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            postfix: new HarmonyMethod(typeof(RecoveryMap), nameof(Resize)));
    }

    private static void Resize() => Find.GameInitData.mapSize = 101;
}

public sealed partial class MachineTests
{
    private static void RecoveryClock(int issue)
    {
        DebugSettings.enableStoryteller = false;
        // Only move the clock before setup. All measured time is advanced by the game.
        float target = issue == Recovery.Edge ? 5.5f / 24 : 0.5f;
        float day = GenLocalDate.DayPercent(Find.CurrentMap);
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame +
            (int)Math.Round(UnityEngine.Mathf.Repeat(target - day, 1f) * 60000));
    }

    private void RunRecovery(int issue, RecoverySave resume)
    {
        using var trace = new StreamWriter(Path.Combine(GenFilePaths.SaveDataFolderPath, Recovery.Cases[issue].File))
            { AutoFlush = true };
        var run = new RecoveryRun(this, trace, issue, resume);
        try
        {
            run.Execute();
            trace.WriteLine($"END {currentCase.AuditedTicks}");
        }
        catch (Exception e)
        {
            trace.WriteLine(e);
            throw;
        }
        finally { RecoveryRun.Observer = null; }
    }

    private sealed partial class RecoveryRun(MachineTests test, StreamWriter trace, int issue, RecoverySave resume)
    {
        private Map Map => test.map;
        private MachineCase Result => test.currentCase;
        private int origin;
        private int Tick => Find.TickManager.TicksGame;
        private int Age => Tick - origin;
        private IntVec3 At(int x, int z) => test.At(x, z);
        private void Note(string text) => trace.WriteLine($"+{Age} {text}");
        private void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidDataException($"+{Age} {reason}");
        }
        private void Mark(string key, bool ok, string text)
        {
            Note($"{key} {ok} {text}");
            test.Check(ok, $"+{Age} {text}");
            Result.Milestones.Add(key);
        }

        private void Save(int next, Func<string> observe)
        {
            var save = new RecoverySave(next, Tick, Age, observe(), null);
            test.SaveWithoutProbe(save.Name);
            string hash = RunRequest.Hash(save.PathIn(GenFilePaths.SaveDataFolderPath));
            Result.Checkpoint = save with { Sha256 = hash };
            Mark("save", save.Tick == Tick && save.Signature == observe(), $"Saved {save.Name} without changing {save.Signature}");
        }

        private void VerifyLoaded(string state)
        {
            Mark("load", resume.Signature == state && Tick == resume.Tick,
                $"Entry before first tick: {state}, expected {resume.Signature}");
        }

        private void ExecuteSetup()
        {
            // Retain the original GameInfo references for the two independent cold loads.
            foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray())
            {
                if (pawn is Pawn_Drone || pawn.Faction?.HostileTo(Faction.OfPlayer) == true)
                {
                    pawn.Destroy(DestroyMode.Vanish);
                    continue;
                }
                pawn.Position = At(-35 + pawn.thingIDNumber % 70, 41);
                pawn.Notify_Teleported(false);
                if (pawn.Faction != Faction.OfPlayer) continue;
                pawn.workSettings?.DisableAll();
                var wait = JobMaker.MakeJob(JobDefOf.Wait);
                wait.expiryInterval = 20000;
                pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
            }
            foreach (var zone in Map.zoneManager.AllZones.ToArray()) zone.Delete();
            test.PrepareMap(true, false, 38, issue >= Recovery.Field ? TerrainDefOf.Soil : null);
            foreach (var item in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
                if (item.def.category == ThingCategory.Item) item.DeSpawn();
            foreach (var c in CellRect.CenteredOn(Map.Center, 38))
            {
                Map.snowGrid.SetDepth(c, 0);
                Map.areaManager.Home[c] = true;
            }
            Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.reachability.ClearCache();
        }

        internal void Execute()
        {
            test.map = Find.CurrentMap;
            DebugSettings.enableStoryteller = false;
            DebugSettings.unlimitedPower = false;
            int entered = Tick;
            origin = entered;
            Require(Map.Size.x == 101 && Map.Size.z == 101, $"Unexpected map size {Map.Size}");
            Require(test.loaded == (resume != null), "Wrong map entry mode");
            if (resume == null) ExecuteSetup();
            else
            {
                Require(resume.Continuation == issue && Tick == resume.Tick &&
                    RunRequest.Hash(RestartPlan.InputPath(GenFilePaths.SaveDataFolderPath)) == resume.Sha256,
                    "Wrong save, starting tick or continuation");
                origin = Tick - resume.Offset;
            }
            Note($"map={Map.Size} tick={Tick} hour={GenLocalDate.HourOfDay(Map)}");
            if (issue < Recovery.Field) Repair();
            else FieldTest();
            Require(Tick - entered == Result.AuditedTicks + Result.AuditStartTick, "Unobserved simulation ticks");
        }

        private void WarmUp(params Building[] buildings)
        {
            bool Live() => buildings.All(b => b.GetComp<CompPowerTrader>() is { PowerNet: not null, PowerOn: true });
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            for (int i = 0; i < 1400 && !Live(); i++) Advance(1);
            test.Check(Live() && !DebugSettings.unlimitedPower, "Live generator grid");
            Result.AuditStartTick = Age;
            origin = Tick;
        }

        private void Grid(Warehouse builder)
        {
            for (int x = -28; x <= 28; x++)
                builder.Building<Building>("HiddenConduit", At(x, 0), Rot4.North, false);
            for (int z = -35; z < 0; z++)
                builder.Building<Building>("HiddenConduit", At(0, z), Rot4.North, false);
            for (int x = -8; x <= 8; x++)
                if (x != 0) builder.Building<Building>("HiddenConduit", At(x, -35), Rot4.North, false);
            for (int x = -8; x <= 8; x += 3)
                builder.Building<Building>("ChemfuelPoweredGenerator", At(x, -37), Rot4.North, false)
                    .GetComp<CompRefuelable>().Refuel(30f);
        }

        private void Step()
        {
            int before = Tick;
            Advance(1);
            Require(Tick == before + 1, "Tick did not advance by one");
            if (issue < Recovery.Field) ObserveRepair();
            else ObserveField();
            Result.AuditedTicks++;
        }

        private void Until(Func<bool> ready, int deadline, string reason)
        {
            while (!ready() && Age < deadline) Step();
            Require(ready() && Age <= deadline, $"Deadline +{deadline}: {reason}");
        }

        private void Through(int deadline)
        {
            while (Age < deadline) Step();
        }
    }
}
