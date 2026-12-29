using System.Reflection;
using System.Text.Json;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private MachineCase currentCase;

    private static (RunRequest Request,LoadedBuild Build) IdentifyRun(string runId)
    {
        string profile = GenFilePaths.SaveDataFolderPath;
        var request = JsonSerializer.Deserialize<RunRequest>(File.ReadAllText(Path.Combine(profile, "request.json")));
        var assembly = typeof(Building_AutoMachineTool).Assembly;
        var build = new LoadedBuild(runId, Environment.ProcessId, VersionControl.CurrentVersionStringWithRev,
            LoadedModManager.RunningModsListForReading.Select(m => m.PackageId).ToArray(), profile,
            assembly.Location, RunRequest.Hash(assembly.Location), RunRequest.Hash(typeof(MachineTests).Assembly.Location),
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
        request.Verify(build);
        Report($"Loaded {build.Version} mod={build.ModVersion} sha256={build.DllSha256}");
        return (request,build);
    }

    private void RunRegressions(string runId)
    {
        var (request,build) = IdentifyRun(runId);
        string profile = build.Profile;
        if (GenCommandLine.TryGetCommandLineArg("rfe-compat", out var action))
        {
            Runtime.Observe(runId);
            if (action == "map")
            {
                RunFactory(request);
                return;
            }
        }

        if (request.Pair != null)
        {
            RunPair(request.Pair, build);
            return;
        }
        if (request.Restart != null)
        {
            RunRestart(request.Restart, build);
            return;
        }
        bool logistics = request.Issues.All(Logistics.Cases.ContainsKey);
        bool recovery = request.Issues.All(Recovery.Cases.ContainsKey);
        if (!logistics && !recovery) PrepareMap();
        var result = new GameResult(build, []);
        foreach (int issue in request.Issues)
        {
            currentCase = new MachineCase(issue);
            result.Cases.Add(currentCase);
            var label = Logistics.Scenario(issue)?.Name ?? $"#{issue}";
            Report($"BEGIN {label}");
            DebugSettings.unlimitedPower = !logistics;
            if (recovery && !loaded) RecoveryClock(issue);
            int start = Find.TickManager.TicksGame;
            try
            {
                if (logistics && GenCommandLine.CommandLineArgPassed("rfe-film-map"))
                {
                    RecoveryClock(issue);
                    start = Find.TickManager.TicksGame;
                    Rand.PushState(FilmPlan.Seed);
                    try { RunLogistics(issue); }
                    finally { Rand.PopState(); }
                }
                else if (logistics) RunLogistics(issue);
                else if (recovery) RunRecovery(issue, request.Resume);
                else switch (issue)
                {
                    case 938: Stonecutting(); break;
                    case 953:
                        RecipeImport(assemblerFirst: true);
                        RecipeImport(assemblerFirst: false);
                        break;
                    case 935: QuarryFuel(); break;
                    case 215: ChunkHauling(); break;
                    case 183: BeltObstacles(); break;
                    case 729: BeltCargoInBills(); break;
                    case 464: SlaughterRules(); break;
                    case 740: Batches(); break;
                    case 890: ExhaustedDrill(); break;
                    case 895: ColdFood(); break;
                    case 13: MarkersOnBelts(); break;
                    case 2: ArchiveStock(); break;
                    case 3: PortsOnAnotherMap(); break;
                    case 4: ArchiveContents(); break;
                    case 5: ArchiveTiming(); break;
                    case 6: StorageOnGravship(); break;
                    case 7: ArchiveInStock(); break;
                    case 8: WagonsFromArchive(); break;
                    case 9: StorageClearing(); break;
                    case 11: DroneLostJob(); break;
                    case 14: DronesOverTraps(); break;
                    case 12: ProductsOntoBelts(); break;
                    case 19: WagonBattery(); break;
                    case 15: WagonDriveCharging(); break;
                    case 16: WagonPowerLink(); break;
                    case 17: WagonConduitRoutes(); break;
                    case 18: WagonDronesClearing(); break;
                    case 20: PowerRestart(); break;
                    case 10: StorageClearingTiming(); break;
                    case 1:
                        BeltSpeeds();
                        TurntablePlaces();
                        break;
                    default: throw new InvalidDataException($"Unknown issue #{issue}");
                }
            }
            catch (Exception e)
            {
                currentCase.Error = e.ToString();
                Report(currentCase.Error);
            }
            currentCase.Ticks = Find.TickManager.TicksGame - start;
            Report($"END {label} {(currentCase.Passed ? "PASS" : "FAIL")} ticks={currentCase.Ticks}");
        }
        RunRequest.Write(Path.Combine(profile, "game-result.json"), result);
        Report(result.Cases.All(c => c.Passed) ? "PASS" : "FAIL");
    }
}
