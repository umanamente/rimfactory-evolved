using System.Text.Json;
using HarmonyLib;
using RimWorld;
using Verse;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class MenuProbe
{
    private static readonly List<string> checks = [];
    private static readonly string run, action;
    private static bool done, restart, window;
    private static string message;
    private static string[] sorted;

    static MenuProbe()
    {
        if (!GenCommandLine.TryGetCommandLineArg("rfe-menu", out action) ||
            !GenCommandLine.TryGetCommandLineArg("rfe-run", out run) || !Guid.TryParseExact(run, "N", out _) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) ||
            Path.GetFullPath(path) != Path.GetFullPath(Runtime.Profile)) return;
        var request = Path.Combine(path, "request.json");
        using var json = JsonDocument.Parse(File.ReadAllText(request));
        if (json.RootElement.GetProperty("RunId").GetString() != run ||
            json.RootElement.GetProperty("Profile").GetString() != path) return;

        // The launcher owns both processes. No Steam or untracked child restart may escape this profile.
        var h = new Harmony(Menu);
        h.Patch(AccessTools.Method(typeof(GenCommandLine), "Restart"), prefix: new HarmonyMethod(typeof(MenuProbe), nameof(Intercept)));
        if (action == "short-write")
            h.Patch(AccessTools.Method(typeof(ModsConfig), "SaveFromList"), postfix: new HarmonyMethod(typeof(MenuProbe), nameof(Truncate)));
        h.Patch(AccessTools.Method(typeof(Root), "Update"), postfix: new HarmonyMethod(typeof(MenuProbe), nameof(Observe)));
    }

    private static bool Intercept() { restart = true; return false; }
    private static bool writing;
    private static void Truncate()
    {
        if (!writing) return;
        using var file = File.OpenWrite(GenFilePaths.ModsConfigFilePath);
        file.SetLength(file.Length - 18);
        checks.Add("Injected short write");
    }

    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException(detail);
        checks.Add(detail);
    }

    private static void Observe()
    {
        if (done || LongEventHandler.AnyEventNowOrWaiting || Find.WindowStack == null) return;
        if (action is "seed" or "auto" && Find.CurrentMap == null) return;
        done = true;
        string error = null;
        try
        {
            Runtime.Observe(run);
            var w = Find.WindowStack.Windows.SingleOrDefault(x => x.GetType().FullName == "RimFactoryEvolved.Conflict.ConflictWindow");
            window = w != null;
            if (action == "seed")
            {
                Check(!window, "Revived control map");
                GameDataSaveLoader.SaveGame("seed");
            }
            else if (action is "menu" or "sort")
            {
                Check(!window && GenScene.InEntryScene, "Normal menu without conflict");
                if (action == "sort") Sort();
            }
            else Dialog(w);
        }
        catch (Exception e) { error = e.ToString(); }
        var backup = Directory.GetFiles(Path.GetDirectoryName(GenFilePaths.ModsConfigFilePath), "ModsConfig.xml.rfe-*.bak");
        Runtime.Write("menu", new MenuState(action, message, window, restart, backup.Length == 1 ? backup[0] : null,
            sorted, checks.ToArray(), error));
        UnityEngine.Application.Quit();
    }

    private static void Dialog(Window w)
    {
        Check(w != null && w.preventSave && w.forcePause, "Conflict dialog blocks saving and pauses");
        object Call(string name) => AccessTools.Method(w.GetType(), name).Invoke(w, null);
        object Field(string name) => AccessTools.Field(w.GetType(), name).GetValue(w);
        message = (string)Call("Message");
        var active = LoadedModManager.RunningModsListForReading.Select(m => m.PackageId).ToArray();
        var key = action == "auto" ? "OutsideMenu" : active.Contains(Lite) ?
            active.Contains(Revived) ? "Both" : "Lite" : "Revived";
        string text = "RFE.Conflict." + key;
        Check(text.CanTranslate() && message.Contains(text.Translate().ToString()), "Translated " + key);
        w.OnCancelKeyPressed();
        w.OnAcceptKeyPressed();
        Check(w.IsOpen && !w.OnCloseRequest(), "Cancel and accept keys cannot dismiss the warning");
        if (action == "cancel")
        {
            Call("OpenMods");
            var page = Find.WindowStack.Windows.OfType<Page_ModsConfig>().Single();
            page.Close();
            Check(w.IsOpen && !page.IsOpen, "Cancelled mod selection");
            return;
        }
        if (action == "cli") Check(message.Contains("RFE.Conflict.CommandLine".Translate().ToString()), "Command line warning");
        if (action == "auto") Check(Current.Game != null && Find.CurrentMap != null, "Developer autoload reached a map");
        if (action == "blocked") Check(Field("notice") != null, "Unverified add-on blocks quick switch");
        if (action == "inspect") return;
        writing = true;
        try { Call("DisableRevived"); Call("DisableRevived"); }
        finally { writing = false; }
        Check((bool)Field("saved") == (action == "switch") && restart == (action == "switch"),
            $"After two requests saved={Field("saved")} restart={restart}");
        if (action == "short-write")
            Check(checks.Contains("Injected short write") && Field("notice") != null, "Failed write reported");
    }

    private static void Sort()
    {
        var orig = ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId).ToList();
        Runtime.VerifyAddons(orig, Check);
        try
        {
            var reversed = orig.Where(id => id != Evolved).ToList();
            reversed.Insert(reversed.IndexOf(Menu), Evolved);
            ModsConfig.SetActiveToList(reversed);
            Check(ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId).SequenceEqual(reversed), "Reversed order applied");
            ModsConfig.TrySortMods();
            sorted = ModsConfig.ActiveModsInLoadOrder.Select(m => m.PackageId).ToArray();
            Check(sorted.Order().SequenceEqual(orig.Order()) &&
                orig.Intersect(Addons).All(id => Array.IndexOf(sorted, Evolved) < Array.IndexOf(sorted, id)), "Manager repaired load order");
            Runtime.VerifyAddons(sorted, Check);
        }
        finally { ModsConfig.SetActiveToList(orig); }

        if (!orig.Contains(Xml)) return;
        foreach (var id in new[] { "All", "Explicit", "Legacy", "Any", "Missing", "LegacyBranch", "LegacyFolder" })
        {
            bool present = DefDatabase<ResearchTabDef>.GetNamedSilentFail("RfeTest" + id) != null;
            Check(present == (id is "Legacy" or "Any" or "All" or "Explicit"), $"XML {id}={present}");
        }
    }
}
