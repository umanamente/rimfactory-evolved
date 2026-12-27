using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

internal sealed record DisplayPlan(string Name, string Language, int Width, int Height, float Scale, bool Restart)
{
    public static readonly DisplayPlan[] All =
    [
        new("en", "English", 1920, 1080, 1, true),
        new("ru", "Russian", 1920, 1080, 1, true),
        new("compact", "Russian", 1024, 640, 1, false),
        new("compact-en", "English", 1024, 640, 1, false),
        new("compact-de", "German", 1024, 640, 1, false),
        new("scaled", "English", 1920, 1080, 1.25f, false),
        new("zh-hans", "ChineseSimplified", 1600, 900, 1, false),
        new("zh-hant", "ChineseTraditional", 1600, 900, 1, false),
        new("ko", "Korean", 1600, 900, 1, false),
        new("pt-br", "PortugueseBrazilian", 1600, 900, 1, false),
        new("uk", "Ukrainian", 1600, 900, 1, false),
        new("it", "Italian", 1600, 900, 1, false),
        new("fi", "Finnish", 1600, 900, 1, false),
        new("fr", "French", 1600, 900, 1, false),
        new("de", "German", 1600, 900, 1, false),
        new("es-es", "Spanish", 1600, 900, 1, false),
        new("es-419", "SpanishLatin", 1600, 900, 1, false)
    ];
    internal static readonly string[] Active = ["brrainz.harmony", "ludeon.rimworld",
        "umanamente.rimfactoryevolved", "umanamente.rfe.interfacetests"];
}

internal sealed record UiRequest(string RunId, string Profile, string Language, DisplayPlan Plan, string Input,
    string Version, string Dll, string Hash, string Helper, string Harmony);
internal sealed record Shot(string Name, int Frame, int Tick, int X, int Y, int Width, int Height);
internal sealed record BuildIcon(string Group, string Def, string Label, string Path, string Texture,
    bool Main, bool Dropdown, bool Matches, string MenuTexture);
internal sealed class UiResult
{
    public int Pid { get; set; }
    public string RunId { get; set; }
    public string Version { get; set; }
    public string Profile { get; set; }
    public string Language { get; set; }
    public string[] Mods { get; set; }
    public string Dll { get; set; }
    public string Hash { get; set; }
    public string Helper { get; set; }
    public string Harmony { get; set; }
    public string Input { get; set; }
    public string Output { get; set; }
    public string State { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public float Scale { get; set; }
    public Dictionary<string,string> Checks { get; init; } = [];
    public List<string> Failures { get; init; } = [];
    public List<string> Warnings { get; init; } = [];
    public List<Shot> Shots { get; init; } = [];
    public List<BuildIcon> Icons { get; init; } = [];
    public List<string> Events { get; init; } = [];
    public List<string> Labels { get; init; } = [];
    public List<string> Definitions { get; init; } = [];
    public List<string> Keys { get; init; } = [];
    public List<string> Injected { get; init; } = [];
    public List<string> MissingGlyphs { get; init; } = [];
    public List<string> Descriptions { get; init; } = [];
    public List<string> Fallback { get; init; } = [];
    public List<string> TranslationErrors { get; init; } = [];

    public void Verify(UiRequest r, int pid)
    {
        if (Pid != pid || RunId != r.RunId || Profile != r.Profile || Version != r.Version ||
            !Mods.SequenceEqual(DisplayPlan.Active) || Language != r.Language || !Path.GetFullPath(Dll).Equals(r.Dll, StringComparison.OrdinalIgnoreCase)
            || Hash != r.Hash || Helper != r.Helper || Harmony != r.Harmony || Input != r.Input)
            throw new InvalidDataException("Wrong process, profile, language, active mods, save or assemblies.");
        if (Math.Abs(Width - r.Plan.Width) > 1 || Math.Abs(Height - r.Plan.Height) > 1 || Math.Abs(Scale - r.Plan.Scale) > .001f)
            throw new InvalidDataException($"Requested {r.Plan.Width}x{r.Plan.Height}@{r.Plan.Scale}, observed {Width}x{Height}@{Scale}.");
        if (Width != r.Plan.Width || Height != r.Plan.Height)
            Warnings.Add($"Window size rounded from {r.Plan.Width}x{r.Plan.Height} to {Width}x{Height}.");
        if (Failures.Count != 0) return;
        string[] shots = r.Input != null ? ["restored"] :
            ["day", "night", "build", "ports", "drills", "tooltip", "limits", "stores", "filter", "map-pick", "output", "group", "group-create", "work", "flight", "done", "order",
             "arm", "arm-filter", "arm-keep", "arm-batches", "arm-group", "batch", "batch-collect", "batch-fill", "batch-map", "batch-line", "stock", "stock-tree", "wagon-glow", "wagon-button", "wagon-upgrades", "wagon-queue", "wagon-research", "wagon-platform", "wagon-supplies", "wagon-picker", "wagon-settings", "wagon-links", "wagon-more", "wagon-battery", "wagon-fleet", "wagon-waits",
             "clearing-sign", "clearing-choice", "clearing-area", "clearing-ask", "clearing-unload", "clearing-alert",
             "report-button", "report-warning", "report-settings", "report-empty", "report"];
        string[] required = r.Input != null ? ["restore", "port", "language", "format", "catalog-coverage"] :
            ["language", "format", "catalog-coverage", "icons", "port", "min", "max", "speed", "scroll", "search", "link", "pick", "output",
             "context", "group", "group-create", "cancel", "drone", "meal", "order", "airborne", "tooltip",
             "arm", "arm-number", "arm-keep", "arm-batches", "batch", "batch-collect", "batch-fill", "stock", "stock-tree", "wagon-short-wire", "wagon-calm-light", "wagon-button", "wagon-window", "wagon-queue", "wagon-supplies", "wagon-picker", "wagon-settings", "wagon-automatic", "wagon-links", "wagon-more", "wagon-fleet", "wagon-map", "wagon-waits", "wagon-leaves",
             "clearing-sign", "clearing-hover", "clearing-choice", "clearing-still", "clearing-area", "clearing-ask", "clearing-unload", "clearing-alert", "clearing-cancel",
             "report-button", "report-warning", "report-hidden", "report", "report-files", "report-names"];
        if (required.Any(k => !Checks.ContainsKey(k)) || shots.Any(s => Shots.Count(i => i.Name == s) != 1) ||
            Shots.Select(s => s.Name).Distinct().Count() != Shots.Count || r.Input == null && Icons.Count == 0 ||
            r.Input == null && r.Plan.Restart && string.IsNullOrEmpty(Output))
            throw new InvalidDataException("Incomplete UI evidence.");
    }
}
