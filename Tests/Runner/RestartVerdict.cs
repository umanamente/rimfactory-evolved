using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;

namespace RimFactory.MachineTests;

internal static class RestartVerdict
{
    public static RestartResult Read(RunRequest request, int pid, List<RestartResult> previous)
    {
        var plan = request.Restart;
        string path = Path.Combine(request.Profile, "game-result.json");
        string log = Path.Combine(request.Profile, "results.txt");
        if (!File.Exists(path) && File.Exists(log))
        {
            string cause = File.ReadLines(log).FirstOrDefault(line => line.StartsWith("FAIL "));
            throw new InvalidDataException($"{plan.Name}: {cause ?? "missing game-result.json"}");
        }
        var result = JsonSerializer.Deserialize<RestartResult>(File.ReadAllText(path));
        request.Verify(result.Build);
        if (result.Build.Pid != pid || previous.Any(s => s.Build.Pid == pid) ||
            plan.Step != previous.Count || result.Step != plan.Step)
            throw new InvalidDataException("Wrong restart step or process.");
        if (result.StartTick < 0 || result.InputSha256 != plan.InputSha256 ||
            (plan.Step > 0 && (result.StartTick != plan.StartTick || result.StartTick != previous[0].StartTick ||
                result.InputSha256 != previous.Last().OutputSha256)))
            throw new InvalidDataException("Wrong checkpoint or simulation start tick.");
        if (!result.Samples.Select(s => s.Offset).SequenceEqual(plan.Offsets) ||
            result.Samples.Any(s => s.Stones.Length != 4 || s.Imports.Length != 2) ||
            File.ReadLines(log).LastOrDefault() != "COMPLETE")
            throw new InvalidDataException("Incomplete restart observations.");
        VerifyFiles(result);
        if (plan.SaveAt > 0) VerifySave(plan.OutputPath(request.Profile), request.Version, result.SaveTick.Value);
        return result;
    }

    public static void VerifySave(string path, string version, int tick)
    {
        var save = XDocument.Load(path).Element("savegame");
        var game = save?.Element("game");
        var meta = save?.Element("meta");
        if ((int?)game?.Element("tickManager")?.Element("ticksGame") != tick ||
            (string)meta?.Element("gameVersion") != version ||
            meta?.Element("modIds")?.Elements("li").Select(e => e.Value)
                .SequenceEqual(RunRequest.Mods, StringComparer.OrdinalIgnoreCase) != true ||
            game.Element("components")?.Elements().Any(e =>
                ((string)e.Attribute("Class"))?.StartsWith("RimFactory.MachineTests.") == true) == true)
            throw new InvalidDataException("Unexpected save tick, version, mods or serialized test component.");
    }

    public static void VerifyFiles(RestartResult result)
    {
        string profile = result.Build.Profile;
        var plan = new RestartPlan(result.Step);
        if (result.Step > 0 && RunRequest.Hash(RestartPlan.InputPath(profile)) != result.InputSha256)
            throw new InvalidDataException("Changed checkpoint copy.");
        if (plan.SaveAt > 0 && (result.SaveTick != result.StartTick + plan.SaveAt ||
            RunRequest.Hash(plan.OutputPath(profile)) != result.OutputSha256))
            throw new InvalidDataException("Missing, changed or mistimed checkpoint.");
    }

    public static List<string> Compare(RestartResult result, RestartResult control)
    {
        const string granite = "Make_StoneBlocksGranite", marble = "Make_StoneBlocksMarble";
        string[] recipes = ["Make_StoneBlocksAny", granite, "Make_StoneBlocksAny", marble];
        var errors = new List<string>();
        var initial = control.Samples[0];
        var plan = new RestartPlan(result.Step);
        var bills = initial.Stones.Select(stone => stone.Bill).ToArray();
        if (result.Step == 1)
        {
            if (result.Changes.Count != 0) errors.Add("resume1: unexpected bill change before the second save");
        }
        else
        {
            var fresh = result.Changes.Where(c => !bills.Contains(c.Bill)).ToList();
            if (result.Changes.Count != 5 || fresh.Count != 1 ||
                fresh[0] is not { Lane: 1, Offset: > 5500 and <= 8000, Before: 1, After: 0 })
                errors.Add($"{plan.Name}: expected four completions and exactly one new granite order");
            for (int i = 0; i < bills.Length; i++)
            {
                var changes = result.Changes.Where(c => c.Bill == bills[i]).ToList();
                if (changes.Count != 1 || changes[0].Lane != i + 1 ||
                    changes[0] is not { Offset: > 1000 and <= 3000, Before: 1, After: 0 })
                    errors.Add($"{plan.Name}: expected exactly one completion for {bills[i]} by +3000");
                else if (result.Step == 2 && !control.Changes.Contains(changes[0]))
                    errors.Add($"{plan.Name}: completion differs from control {changes[0]}");
            }
        }
        foreach (var sample in result.Samples)
        {
            int t = sample.Offset;
            var expected = control.Samples.Single(s => s.Offset == t);
            void Require(bool ok, string message)
            {
                if (!ok) errors.Add($"{plan.Name} +{t} {message}");
            }

            Require(sample.Tick == control.StartTick + t && sample.MapId == initial.MapId,
                $"expected map {initial.MapId} at tick {control.StartTick + t}, got {sample.MapId} at {sample.Tick}");
            int total = t < 3000 ? 0 : t < 8000 ? 80 : 100;
            Require(sample.BlocksOnMap == total && sample.LooseInputs == 0,
                $"expected {total} blocks and no loose inputs, got {sample.BlocksOnMap} and {sample.LooseInputs}");
            if (t < 3000)
                Require(sample.Stones.Select(s => s.HeldId).Distinct().Count() == 4, "duplicate held input ID");
            for (int i = 0; i < 4; i++)
            {
                var stone = sample.Stones[i];
                var first = initial.Stones[i];
                var reference = expected.Stones[i];
                bool extra = i == 0 && t > 5000;
                bool active = t < 3000 || (extra && t < 8000);
                int blocks = t < 3000 ? 0 : extra && t >= 8000 ? 40 : 20;
                Require(stone.Table == first.Table && stone.Machine == first.Machine && stone.Bill == first.Bill &&
                    stone.Recipe == recipes[i] && stone.Bound && stone.Reserved && stone.Buffered == 0 &&
                    stone.Remaining == (t < 3000 ? 1 : 0) && stone.ExtraRemaining == (extra ? active ? 1 : 0 : -1) &&
                    stone.Granite == (i < 2 ? blocks : 0) && stone.Marble == (i < 2 ? 0 : blocks) &&
                    stone.Consumed != active && (active
                        ? stone.State == "Working" && stone.HeldId != null && stone.WorkTicks > 0 &&
                            stone.HeldDef == (i < 2 ? "ChunkGranite" : "ChunkMarble") &&
                            (extra || (stone.HeldId == first.HeldId && stone.WorkTicks == first.WorkTicks + t - 500))
                        : stone.State == "Ready" && stone.HeldId == null),
                    $"S.A.L. {i + 1} expected {blocks} blocks, working={active}. Actual {stone}");
                // A new job is independently scheduled in each branch and receives a fresh input ID.
                if (result.Step > 0 && !extra)
                    Require(stone == reference, $"S.A.L. {i + 1} differs from control {reference}. Actual {stone}");
            }
            for (int i = 0; i < 2; i++)
            {
                var db = sample.Imports[i];
                var first = initial.Imports[i];
                string learned = t < 3000 ? "" : t < 5000 ? granite : granite + "," + marble;
                Require(db.Database == first.Database && db.Assembler == first.Assembler && db.Linked && db.Subscribers == 1 &&
                    db.Active == (t < 3000 ? granite : t < 5000 ? marble : null) &&
                    db.Queue == (t < 3000 ? marble : "") && db.Learned == learned && db.Imported == learned &&
                    (t < 5000 ? db.WorkLeft > 0 : db.WorkLeft == 0),
                    $"import {i + 1} has unexpected work or subscribers. Actual {db}");
                Require(db == expected.Imports[i], $"import {i + 1} differs from control {expected.Imports[i]}. Actual {db}");
            }

            var drill = sample.Running;
            bool Same(DrillState a, DrillState b) => a.Machine == b.Machine && a.Progress == b.Progress &&
                a.Produced == b.Produced && Math.Abs(a.Fuel - b.Fuel) < 0.001f;
            Require(Same(sample.Empty, new DrillState(initial.Empty.Machine, 0, 0, 0)), $"empty drill changed {sample.Empty}");
            if (t % 250 == 0)
            {
                var target = new DrillState(initial.Running.Machine, 70 - t * 10f / 60000, t % 2000, t / 2000);
                Require(Same(drill, target), $"expected {target}. Actual {drill}");
            }
            Require(Same(drill, expected.Running), $"drill differs from control {expected.Running}. Actual {drill}");
        }
        return errors;
    }
}
