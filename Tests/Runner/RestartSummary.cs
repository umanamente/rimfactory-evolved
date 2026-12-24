using System.Text;

namespace RimFactory.MachineTests;

internal static class RestartSummary
{
    public static void Append(StringBuilder summary, string folder, List<RestartResult> stages, List<string> differences)
    {
        summary.AppendLine("\n## Two cold restarts\n");
        summary.AppendLine("Controlled power, no random machine breakdowns, one drop per 2,000 active drill ticks. " +
            "Storyteller disabled, initial hostile pawns removed before setup. " +
            "Only the control creates a map. Both full branches issue a new granite bill after +5,000.");
        summary.AppendLine($"\nCompleted processes {stages.Count}/3 · discrepancies {differences.Count}");
        foreach (var message in differences) summary.AppendLine($"\n- **FAIL** {message}");
        foreach (int step in new[] { 0, 1, 2 })
        {
            var plan = new RestartPlan(step);
            string profile = step == 0 ? "profile" : plan.Name;
            string[] paths = [profile + "/request.json", profile + "/game-result.json", profile + "/results.txt",
                plan.Name + ".stdout.txt", plan.Name + ".stderr.txt"];
            if (!paths.Any(path => File.Exists(Path.Combine(folder, path)))) continue;
            summary.AppendLine($"\n### {plan.Name}\n");
            summary.AppendLine(string.Join(" · ", paths.Where(path => File.Exists(Path.Combine(folder, path)))
                .Select(path => $"[{Path.GetFileName(path)}]({path})")));
            if (step >= stages.Count) continue;
            var result = stages[step];
            summary.AppendLine($"\nPID {result.Build.Pid} · RimWorld {result.Build.Version} · Evolved {result.Build.ModVersion} · start {result.StartTick}  ");
            summary.AppendLine($"Loaded DLL SHA-256 `{result.Build.DllSha256}`  ");
            if (step > 0) summary.AppendLine($"[Loaded copy]({profile}/Saves/{RestartPlan.AutoSave}) SHA-256 `{result.InputSha256}`  ");
            if (result.SaveTick != null) summary.AppendLine($"[Saved at {result.SaveTick}]({profile}/Saves/{plan.SaveName}.rws) SHA-256 `{result.OutputSha256}`  ");
            if (result.Changes.Count > 0)
                summary.AppendLine("\nBill changes by lane · " + string.Join(" · ", result.Changes
                    .Select(c => $"L{c.Lane} +{c.Offset} ({c.Before} → {c.After})")));
            summary.AppendLine("\n| Offset | Tick | Held | Blocks by lane | Total | Imported | Subscribers | Fuel | Progress | Drops |");
            summary.AppendLine("|---:|---:|---:|---|---:|---|---|---:|---:|---:|");
            foreach (var s in result.Samples)
            {
                string blocks = string.Join("/", s.Stones.Select(v => v.Granite + v.Marble));
                string learned = string.Join("/", s.Imports.Select(v => v.Imported.Split(',', StringSplitOptions.RemoveEmptyEntries).Length));
                string listeners = string.Join("/", s.Imports.Select(v => v.Subscribers));
                summary.AppendLine($"| +{s.Offset} | {s.Tick} | {s.Stones.Count(v => v.HeldId != null)} | {blocks} | {s.BlocksOnMap} | " +
                    $"{learned} | {listeners} | {s.Running.Fuel:F5} | {s.Running.Progress} | {s.Running.Produced} |");
            }
        }
    }
}
