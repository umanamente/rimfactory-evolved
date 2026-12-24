using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RimFactory.MachineTests;

internal static class UiRegressions
{
    internal static bool Matches(string id, string line) => id switch
    {
        "UI-INSPECT" => line.StartsWith("Inspect pane overlaps back:") || line.StartsWith("Inspect pane overlaps unlink:"),
        "UI-PORT-RU" => line.StartsWith("Truncated: Порт ввода-вывода хранилища ("),
        "UI-PORT-ZH-S" => line.StartsWith("Truncated: 仓储平台I/O接口 ("),
        "UI-PORT-ZH-T" => line.StartsWith("Truncated: 存儲單元I/O介面 ("),
        "L10N-FALLBACK" => line is "English fallback: RFE_Ports_Port" or "English fallback: RFE_Ports_Store"
            or "English fallback: RFE_Ports_Close" or "English fallback: RFE_Output_Button"
            or "English fallback: RFE_MachineSettings_Group",
        "L10N-FORGET" => line == "Russian missing PRF_RecipeTab_Button_Forget",
        "L10N-ORDO" => (line.StartsWith("Main/ChineseTraditional/Keyed/") ||
            line.StartsWith("Compatibility/Insanity/ChineseTraditional/Keyed/")) &&
            line.Contains(" PaperclipFactory_OrdoText malformed formatting"),
        "L10N-SPEED" => line.StartsWith("Main/ChineseSimplified/AtomicReconstructionTab_Speed arguments: [0 1] vs [0 0 1]"),
        "L10N-INSANITY" => line.StartsWith("Compatibility/Insanity/ChineseTraditional/DefInjected/") &&
            line.Contains(" ResearchProjectDef/PRFRiemannHypothesis.description malformed formatting"),
        _ => false
    };

    private record Finding(string Case, string Profile, string Status, string[] Evidence, string Frame, string ImageHash);

    internal static int Review(string source, string output)
    {
        var rows = new List<Finding>();
        var id = Path.GetFileName(source);
        string catalog = Path.Combine(source,"catalogs.json");
        using var data = JsonDocument.Parse(File.ReadAllBytes(catalog));
        string[] errors = data.RootElement.GetProperty("Errors").Deserialize<string[]>();
        void Record(string key,string name,bool valid,string[] details,string frame = null,string hash = null)
        {
            var hits = details.Where(s => Matches(key,s)).ToArray();
            rows.Add(new(key,name,!valid ? "NO_EVIDENCE" : hits.Length > 0 ? "REPRODUCED" : "NOT_OBSERVED",hits,frame,hash));
        }
        var catalogs = data.RootElement.GetProperty("Catalogs").EnumerateArray().ToArray();
        bool Has(string language,string field) => catalogs.Any(c => c.GetProperty("Scope").GetString() == "Main" &&
            c.GetProperty("Language").GetString() == language && c.GetProperty("Keyed").TryGetProperty(field,out _));
        const string forget = "PRF_RecipeTab_Button_Forget";
        Record("L10N-FORGET","Main/Russian",Has("English",forget) && catalogs.Any(c =>
            c.GetProperty("Scope").GetString() == "Main" && c.GetProperty("Language").GetString() == "Russian" &&
            c.GetProperty("Keyed").EnumerateObject().Any()),Has("Russian",forget) ? [] : ["Russian missing " + forget]);
        foreach (string key in new[] { "L10N-ORDO","L10N-SPEED","L10N-INSANITY" })
        {
            string scope = key == "L10N-INSANITY" || key == "L10N-ORDO" &&
                catalogs.Any(c => c.GetProperty("Scope").GetString() == "Compatibility/Insanity" &&
                    c.GetProperty("Language").GetString() == "ChineseTraditional" &&
                    c.GetProperty("Keyed").TryGetProperty("PaperclipFactory_OrdoText",out _))
                ? "Compatibility/Insanity" : "Main";
            string lang = key == "L10N-SPEED" ? "ChineseSimplified" : "ChineseTraditional";
            string field = key == "L10N-SPEED" ? "AtomicReconstructionTab_Speed" : key == "L10N-ORDO" ?
                "PaperclipFactory_OrdoText" : "ResearchProjectDef/PRFRiemannHypothesis.description";
            Record(key,scope + "/" + lang,catalogs.Any(c => c.GetProperty("Scope").GetString() == scope &&
                c.GetProperty("Language").GetString() == lang &&
                c.GetProperty(key == "L10N-INSANITY" ? "DefInjected" : "Keyed").TryGetProperty(field,out _)),errors);
        }
        string ui = Path.Combine(source,"ui.json");
        string dll = null;
        if (File.Exists(ui))
        {
            using var report = JsonDocument.Parse(File.ReadAllBytes(ui));
            dll = report.RootElement.GetProperty("DllSha256").GetString();
            foreach (var trial in report.RootElement.GetProperty("Trials").EnumerateArray())
            {
                string name = trial.GetProperty("Name").GetString();
                string key = name switch { "compact" => "UI-INSPECT", "ru" => "UI-PORT-RU",
                    "zh-hans" => "UI-PORT-ZH-S", "zh-hant" => "UI-PORT-ZH-T", _ => null };
                bool fallback = name is "zh-hans" or "zh-hant" or "ko" or "pt-br";
                if (key == null && !fallback) continue;
                var actual = trial.GetProperty("Actual").Deserialize<UiResult>();
                void Screen(string symptom,string frame)
                {
                    var path = Path.Combine(source,name,frame + ".png");
                    string hash = File.Exists(path) ? RunRequest.Hash(path) : null;
                    bool valid = actual?.RunId == id && actual.Hash == dll && actual.Pid > 0 &&
                        actual.Checks.ContainsKey("search") && actual.Checks.ContainsKey("max") &&
                        actual.Checks.ContainsKey("group") && actual.Labels.Count > 0 &&
                        trial.GetProperty("Status").GetString() != "FAIL" && hash != null &&
                        trial.GetProperty("Images").TryGetProperty(frame,out var saved) && saved.GetString() == hash;
                    Record(symptom,name,valid,actual?.Warnings.ToArray() ?? [],frame,hash);
                }
                if (key != null) Screen(key,key == "UI-INSPECT" ? "filter" : "limits");
                if (fallback) Screen("L10N-FALLBACK","group");
            }
        }
        RunRequest.Write(Path.Combine(output,"regressions.json"),new { Run = id, Dll = dll,
            CatalogHash = RunRequest.Hash(catalog), UiHash = File.Exists(ui) ? RunRequest.Hash(ui) : null, Cases = rows });
        foreach (var row in rows) Console.WriteLine($"{row.Case} {row.Status}");
        return rows.Any(r => r.Status == "NO_EVIDENCE") ? 2 : rows.Any(r => r.Status == "REPRODUCED") ? 1 : 0;
    }
}
