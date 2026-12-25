using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace RimFactory.MachineTests;

/// <summary>Line and branch coverage of the mod's own code by the offline tests.</summary>
internal sealed class CoverageReport
{
    internal sealed record Row(string Name, int Lines, int CoveredLines, int Branches, int CoveredBranches)
    {
        public double LinePercent => Percent(CoveredLines, Lines);
        public double BranchPercent => Percent(CoveredBranches, Branches);
        private static double Percent(int part, int whole) => whole == 0 ? 0 : 100.0 * part / whole;
    }

    // The mod assembly decides what there is to cover. The value says whether a test reached it.
    private readonly Dictionary<(string File, int Line), bool> lines = [];
    private readonly Dictionary<(string File, string Method, int Line, int Path, int Ordinal), bool> branches = [];

    /// <summary>Reads a Coverlet JSON report. A module other than the mod only marks code that the mod also has.</summary>
    public void Add(string json, string root)
    {
        using var report = JsonDocument.Parse(json);
        foreach (var module in report.RootElement.EnumerateObject().OrderByDescending(m => IsMod(m.Name)))
            foreach (var source in module.Value.EnumerateObject())
            {
                string file = Path.GetRelativePath(root, source.Name).Replace('\\', '/');
                foreach (var method in source.Value.EnumerateObject().SelectMany(c => c.Value.EnumerateObject()))
                {
                    foreach (var line in method.Value.GetProperty("Lines").EnumerateObject())
                        Mark(lines, (file, int.Parse(line.Name)), line.Value.GetInt32() > 0, IsMod(module.Name));
                    foreach (var branch in method.Value.GetProperty("Branches").EnumerateArray())
                        Mark(branches, (file, method.Name, branch.GetProperty("Line").GetInt32(), branch.GetProperty("Path").GetInt32(),
                            branch.GetProperty("Ordinal").GetInt32()), branch.GetProperty("Hits").GetInt32() > 0, IsMod(module.Name));
                }
            }
    }

    private static bool IsMod(string module) => module == "ProjectRimFactory.dll";

    private static void Mark<TKey>(Dictionary<TKey, bool> all, TKey key, bool hit, bool add)
    {
        if (all.TryGetValue(key, out bool before)) all[key] = before || hit;
        else if (add) all[key] = hit;
    }

    public Row Total => Rows(_ => "Total").SingleOrDefault() ?? new("Total", 0, 0, 0, 0);

    public List<Row> Rows(Func<string, string> group)
    {
        var branch = branches.GroupBy(b => group(b.Key.File)).ToDictionary(g => g.Key, g => (All: g.Count(), Hit: g.Count(b => b.Value)));
        return [.. lines.GroupBy(l => group(l.Key.File)).Select(g => new Row(g.Key, g.Count(), g.Count(l => l.Value),
            branch.GetValueOrDefault(g.Key).All, branch.GetValueOrDefault(g.Key).Hit)).OrderBy(r => r.Name, StringComparer.Ordinal)];
    }

    /// <summary>Core, Compatibility or one folder of Modules.</summary>
    public static string Module(string file) => file.Split('/') is ["Modules", var name, _, ..] ? name : file.Split('/')[0];

    /// <summary>The folder that holds the code of one feature, such as Modules/Storage/Ports.</summary>
    public static string Area(string file)
    {
        var parts = file.Split('/');
        return string.Join('/', parts.Take(Math.Min(parts.Length - 1, 3)).TakeWhile(p => p != "Code"));
    }

    public string Markdown()
    {
        static string Line(Row r) => FormattableString.Invariant(
            $"| {r.Name} | {r.LinePercent:F1}% | {r.CoveredLines:N0} of {r.Lines:N0} | {r.BranchPercent:F1}% | {r.CoveredBranches:N0} of {r.Branches:N0} |");
        const string head = " | Lines | | Branches | |\n|---|---:|---:|---:|---:|\n";
        return "# Coverage by the offline tests\n\nUnit and performance tests only. Scenarios that run in the game are not counted.\n\n" +
            "| Module" + head + string.Join('\n', Rows(Module).Append(Total).Select(Line)) +
            "\n\n## Largest areas without coverage\n\n| Area" + head +
            string.Join('\n', Rows(Area).OrderByDescending(r => r.Lines - r.CoveredLines).Take(20).Select(Line)) + "\n";
    }

    public static async Task<int> Run(string root, string folder, Func<ProcessStartInfo, string, Task<int>> execute)
    {
        // Both projects share one build. Without optimization every source line keeps its own instructions.
        // The release build hides checkout paths, and Coverlet needs them to find the sources.
        string[] shared = ["-c", "Release", "--artifacts-path", Path.Combine(folder, "work", "build"),
            "-p:Optimize=false", "-p:DebugType=portable", "-p:PathMap=", "-p:MeasureCoverage=true"];
        // The performance project references the mod assembly, so its report comes first and lists all code.
        var report = new CoverageReport();
        foreach (string project in new[] { "Performance/ProjectRimFactory.PerformanceTests", "Unit/ProjectRimFactory.Tests" })
        {
            string name = project.Split('/')[0].ToLowerInvariant(), results = Path.Combine(folder, name);
            var test = new ProcessStartInfo("dotnet") { WorkingDirectory = root };
            foreach (string arg in (string[])["test", $"Tests/Projects/{project}.csproj", .. shared, "--collect:XPlat Code Coverage",
                         "--settings", "Tests/Projects/coverage.runsettings", "--results-directory", results]) test.ArgumentList.Add(arg);
            if (await execute(test, name) != 0) throw new InvalidOperationException($"The {name} tests failed. See {name}.stdout.txt.");
            report.Add(File.ReadAllText(Directory.GetFiles(results, "coverage.json", SearchOption.AllDirectories).Single()), root);
        }
        // An empty report means that Coverlet did not find the sources, not that nothing is covered.
        if (report.Total.CoveredLines == 0) throw new InvalidDataException("Coverlet measured no code of the mod.");
        File.WriteAllText(Path.Combine(folder, "coverage.md"), report.Markdown());
        File.WriteAllText(Path.Combine(folder, "coverage.json"), JsonSerializer.Serialize(new
        {
            report.Total, Modules = report.Rows(Module), Areas = report.Rows(Area), Files = report.Rows(f => f)
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(report.Markdown());
        return 0;
    }
}
