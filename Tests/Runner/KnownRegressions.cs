using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RimFactory.MachineTests;

// Match a recorded symptom, never the whole suite exit code. A non-match is not a fix.
internal static class KnownRegressions
{
    internal static bool Logistics(int issue, string error, string trace)
    {
        if (issue == 10001 && error.StartsWith("System.TimeoutException:") && error.Contains("after 1050 ticks: retry delivery.") &&
            error.Contains("slots=768 index=768 pending=0") && Regex.IsMatch(error, @"Uranium\d+=9@\("))
        {
            foreach (Match deposit in Regex.Matches(trace, @"actor=(Human\d+) incoming=True (Steel\d+) x75\b"))
            {
                var id = deposit.Groups[2].Value;
                int ground = trace.IndexOf(id + "=75@(", StringComparison.Ordinal);
                int carry = trace.IndexOf(id + "=75@" + deposit.Groups[1].Value + ":reserved", StringComparison.Ordinal);
                if (ground >= 0 && ground < carry && carry < deposit.Index) return true;
            }
        }
        if (issue == 10003 && error.StartsWith("System.InvalidOperationException:") &&
            error.Contains("DSU physical stacks=1, index=0, pending=1"))
        {
            foreach (Match m in Regex.Matches(trace, @"\+(\d+) port=\S+ actor=Human\d+ incoming=True (Steel\d+) x14\b"))
                if (error.Contains("+" + m.Groups[1] + " DSU ") && trace[m.Index..].Split('\n').Any(line =>
                    line.StartsWith("+" + m.Groups[1] + " ") && line.Contains(m.Groups[2] + "=14@DSU") &&
                    line.Contains("slots=1 index=0 pending=1"))) return true;
        }
        return false;
    }

    internal static bool Addon(string key, string failure, string log) => key switch
    {
        "DRONES-FUEL" => Regex.IsMatch(failure, @"\bWarDroneStation fuel components=2 \([^)]*/20, [^)]*/10\), expected 1\b"),
        "MAT-FOSSIL" => log.Contains("ERROR Config error in PRF_Fossil: is smeltable but does not give anything for smelting."),
        "MAT-CONCRETE" => log.Contains("ERROR Could not load Texture2D at 'Misc/Concrete'") &&
            log.Contains("ERROR MatFrom with null sourceTex."),
        _ => false
    };

    private record Observation(string Case, string Profile, string Stage, string Status, int Pid, string Input);

    internal static bool LateGold(string events)
    {
        int first = events.IndexOf("gold=0 carried=, output=7",StringComparison.Ordinal);
        if (first < 0) return false;
        var carry = Regex.Match(events[first..], @"gold=0 carried=,Gold\d+ output=0");
        return carry.Success && events[(first + carry.Index)..].Contains("DSU 768/768 power=True jade=8 gold=7 carried=, output=0");
    }

    internal static bool Dominant(string saveLog, string loadLog)
    {
        var missing = Regex.Match(saveLog, @"load ID (Thing_Steel\d+) is referenced \(xml node name: dominant\) but is not deep-saved");
        return missing.Success && loadLog.Contains("Could not resolve reference to object with loadID " + missing.Groups[1].Value + " ");
    }

    internal static int Review(string source, string output)
    {
        var id = Path.GetFileName(source);
        var evidence = new Dictionary<string,string>();
        string Read(string relative)
        {
            string path = Path.Combine(source, relative);
            if (!File.Exists(path)) return null;
            var bytes = File.ReadAllBytes(path);
            evidence[relative] = Convert.ToHexString(SHA256.HashData(bytes));
            return System.Text.Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
        }
        JsonElement Data(string relative) => JsonSerializer.Deserialize<JsonElement>(Read(relative) ?? "{}");
        if (File.Exists(Path.Combine(source,"catalogs.json")))
            return UiRegressions.Review(source,output);
        var report = Data("result.json");
        var rows = new List<Observation>();
        string dll = report.TryGetProperty("DllSha256",out var hash) ? hash.GetString() : null;
        if (report.TryGetProperty("Stages",out var migration))
        {
            foreach (string colony in new[] { "combined", "D-MIG-03-stone" })
            {
                if (!migration.EnumerateArray().Any(t => t.GetProperty("Colony").GetString() == colony)) continue;
                var original = Data(colony + "/original/observed.json");
                string input = original.TryGetProperty("Output",out var saved) ? saved.GetString() : null;
                string file = colony + "/original/Saves/checkpoint.rws";
                string saveLog = Read(colony + "/original/game.stdout.txt");
                if (File.Exists(Path.Combine(source,file)))
                {
                    using var stream = File.OpenRead(Path.Combine(source,file));
                    evidence[file] = Convert.ToHexString(SHA256.HashData(stream));
                }
                foreach (var stage in new[] { "control", "migration" })
                {
                    string path = $"{colony}/{stage}";
                    var obs = Data(path + "/observed.json");
                    string log = Read(path + "/game.stdout.txt");
                    bool gold = colony == "combined";
                    int pid = obs.TryGetProperty("Build",out var b) ? b.GetProperty("Pid").GetInt32() : 0;
                    bool ready = pid > 0 && input != null && evidence.GetValueOrDefault(file) == input &&
                        b.GetProperty("RunId").GetString() == id && obs.GetProperty("Input").GetString() == input &&
                        !string.IsNullOrWhiteSpace(log) && (gold || !string.IsNullOrWhiteSpace(saveLog));
                    if (stage == "migration" && ready) dll = b.GetProperty("DllSha256").GetString();
                    var trace = obs.TryGetProperty("Events",out var events) ? string.Join("\n",events.EnumerateArray().Select(e => e.GetString())) : "";
                    bool found = gold ? LateGold(trace) : Dominant(saveLog ?? "", log ?? "");
                    if (gold && !trace.Contains("gold=0 carried=, output=7")) ready = false;
                    rows.Add(new(gold ? "MIG-GOLD" : "MIG-DOMINANT",colony,stage,
                        !ready ? "NO_EVIDENCE" : found ? "REPRODUCED" : "NOT_OBSERVED",pid,input));
                }
            }
        }
        else foreach (var profile in report.GetProperty("Profiles").EnumerateArray())
        {
            var name = profile.GetProperty("Name").GetString();
            if (name is not ("core" or "drones" or "materials" or "addons" or "migrate-drones" or "migrate-materials" or "recipes" or "recipes-fridge")) continue;
            var stages = name == "core" ? new[] { "logistics" } : name.StartsWith("recipes") ?
                ["logistics", "new", "reload"] : name.StartsWith("migrate-") ?
                ["new", "control", "reload"] : ["new", "reload"];
            foreach (var stage in stages)
            {
                var t = profile.GetProperty("Trials").EnumerateArray().FirstOrDefault(x => x.GetProperty("Path").GetString() == stage);
                string path = $"{name}/{stage}";
                bool present = t.ValueKind == JsonValueKind.Object;
                int pid = present && int.TryParse(t.GetProperty("Pid").ToString(), out int value) ? value : 0;
                bool valid = pid > 0 && t.GetProperty("Exit").ToString() == "0" &&
                    (!t.TryGetProperty("EvidenceVerified", out var verified) || verified.GetBoolean());
                void Record(string key, bool ok, bool match)
                {
                    var state = !valid || !ok ? "NO_EVIDENCE" : match ? "REPRODUCED" : "NOT_OBSERVED";
                    rows.Add(new(key, name, stage, state, pid, present ? t.GetProperty("Input").GetString() : null));
                }
                if (name == "core")
                {
                    var game = Data(path + "/game-result.json");
                    valid &= game.TryGetProperty("Build", out var build) && build.GetProperty("RunId").GetString() == id &&
                        build.GetProperty("Pid").GetInt32() == pid &&
                        build.GetProperty("DllSha256").GetString() == report.GetProperty("DllSha256").GetString();
                    foreach (var (issue, file, key) in new[] { (10001,"S01a","S01-RETURN"), (10003,"S02a","S02-INDEX") })
                    {
                        var test = game.TryGetProperty("Cases", out var cases) ? cases.EnumerateArray()
                            .FirstOrDefault(x => x.GetProperty("Issue").GetInt32() == issue) : default;
                        var trace = Read($"{path}/{file}.txt");
                        var error = test.ValueKind == JsonValueKind.Object ? test.GetProperty("Error").GetString() : null;
                        Record(key, test.ValueKind == JsonValueKind.Object && !string.IsNullOrWhiteSpace(trace),
                            Logistics(issue, error ?? "", trace ?? ""));
                    }
                    continue;
                }
                if (stage == "logistics")
                {
                    var game = Data(path + "/game-result.json");
                    valid &= game.TryGetProperty("Build", out var build) && build.GetProperty("RunId").GetString() == id &&
                        build.GetProperty("Pid").GetInt32() == pid &&
                        build.GetProperty("DllSha256").GetString() == report.GetProperty("DllSha256").GetString();
                    string errors = Read(path + ".stdout.txt");
                    foreach (string key in new[] { "MAT-FOSSIL", "MAT-CONCRETE" })
                        Record(key, !string.IsNullOrWhiteSpace(errors), Addon(key, "", errors ?? ""));
                    continue;
                }
                var runtime = Data(path + "/runtime.json");
                var result = Data(path + "/factory.json");
                string log = Read(path + ".stdout.txt");
                valid &= runtime.TryGetProperty("Run", out var run) && run.GetString() == id &&
                    runtime.GetProperty("Pid").GetInt32() == pid && result.TryGetProperty("AtEntry", out _);
                string failure = result.TryGetProperty("Error", out var f) ? f.GetString() ?? "" : "";
                foreach (var key in new[] { "DRONES-FUEL", "MAT-FOSSIL", "MAT-CONCRETE" })
                    if (name == "addons" || (key == "DRONES-FUEL" ? name.EndsWith("drones") :
                        name.EndsWith("materials") || name.StartsWith("recipes")))
                        Record(key, key == "DRONES-FUEL" ? result.TryGetProperty("Error", out _) : !string.IsNullOrWhiteSpace(log),
                            Addon(key, failure, log ?? ""));
            }
        }
        File.WriteAllText(Path.Combine(output, "regressions.json"), JsonSerializer.Serialize(new { Run = id,
            Dll = dll, Cases = rows, Evidence = evidence }, new JsonSerializerOptions { WriteIndented = true }));
        foreach (var row in rows)
            Console.WriteLine($"{row.Case} {row.Profile}/{row.Stage} {row.Status}");
        return rows.Count == 0 || rows.Any(r => r.Status == "NO_EVIDENCE") ? 2 : rows.Any(r => r.Status == "REPRODUCED") ? 1 : 0;
    }
}
