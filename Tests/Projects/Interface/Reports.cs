using System.IO.Compression;
using HarmonyLib;
using ProjectRimFactory.Common;
using ModReports;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private IEnumerable<int> Reports()
    {
        Select(cooker);
        yield return 4;
        var button = ReportButton.Place;
        var pane = Find.MainTabsRoot.OpenTab.TabWindow.windowRect;
        Check("report-button", ReportButton.Supports(cooker) && pane.Contains(button.min) && pane.Contains(button.max), $"{button} in {pane}");
        Events.Cursor = button.center;
        yield return 40;
        Shot("report-button", pane);
        yield return 4;
        Events.Cursor = new Vector2(20, 160);

        // An order without ingredients gives the machine a warning.
        var order = new Bill_Production(DefDatabase<RecipeDef>.GetNamed("CookMealLavish")) { repeatMode = BillRepeatModeDefOf.Forever };
        cooker.BillStack.AddBill(order);
        Camera();
        for (int i = 0; i < 40 && !ReportMod.Current.Warns(cooker); i++) { Advance(30); yield return 2; }
        Check("report-warning", ReportMod.Current.Warns(cooker), cooker.GetInspectString());
        Shot("report-warning");
        yield return 4;
        cooker.BillStack.Delete(order);
        Find.WindowStack.Add(new Dialog_ModSettings(LoadedModManager.GetMod<ProjectRimFactory_ModComponent>()));
        yield return 8;
        Shot("report-settings"); // The window of the game is larger than the smallest screen.
        yield return 5;

        // The button of the machine opens the window. The window stays hidden until the picture of the colony is taken.
        Find.WindowStack.TryRemove(typeof(Dialog_ModSettings), false);
        yield return 2;
        Click(ReportButton.Place.center);
        for (int i = 0; i < 60 && Panel("ReportWindow") == null; i++) yield return 1;
        Check("report-hidden", Panel("ReportWindow") is { doWindowBackground: false }, "The colony is visible for the picture");
        float end = Time.realtimeSinceStartup + 12;
        var accepted = (Task<bool>)AccessTools.Field(typeof(ReportWindow), "accepted").GetValue(Panel("ReportWindow"));
        while (Time.realtimeSinceStartup < end && !accepted.IsCompleted) yield return 1;
        yield return 10;
        var window = Panel("ReportWindow");
        var area = window.windowRect;
        string picture = (string)AccessTools.Field(typeof(ReportWindow), "pictureFile").GetValue(window);
        Check("report", OnScreen(area) && window.doWindowBackground && File.Exists(picture), $"{area}, picture {File.Exists(picture)}");
        Shot("report-empty", area);
        yield return 5;
        AccessTools.Field(typeof(ReportWindow), "what").SetValue(window, "The meal stays in the machine.\nIt worked yesterday.");
        yield return 4;
        Shot("report", area);
        yield return 5;

        var data = ReportData.Collect("The meal stays in the machine.", "", false, File.ReadAllBytes(picture), false);
        data.Pack();
        using (var zip = ZipFile.OpenRead(ReportData.Archive))
        {
            string text = new StreamReader(zip.GetEntry("report.txt").Open()).ReadToEnd();
            string all = string.Join("\n", zip.Entries.Where(e => e.Name.EndsWith(".txt") || e.Name.EndsWith(".log") || e.Name.EndsWith(".xml"))
                .Select(e => new StreamReader(e.Open()).ReadToEnd()));
            string[] files = ["report.txt", "mods.txt", "Player.log", "screenshot.jpg"];
            Check("report-files", files.All(name => zip.GetEntry(name)?.Length > 0) && text.Contains(cooker.def.defName) &&
                text.Contains("Saved state:") && !text.Contains("Could not read"), string.Join(", ", zip.Entries.Select(e => $"{e.FullName} {e.Length}")));
            Check("report-names", !all.Contains(@"\Users\" + Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
                !all.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase), "No names of the account or the computer");
        }

        if (accepted.Result)
        {
            Click(new Vector2(area.center.x, area.yMax - 18 - 68));
            end = Time.realtimeSinceStartup + 60;
            string State() => AccessTools.Field(typeof(ReportWindow), "state").GetValue(window).ToString();
            while (Time.realtimeSinceStartup < end && State() is "Writing" or "Working") yield return 1;
            yield return 4;
            Check("report-sent", State() == "Sent", (string)AccessTools.Field(typeof(ReportWindow), "message").GetValue(window));
            Shot("report-sent", area);
            yield return 5;
        }
        window.Close(false);
        yield return 4;

        // A local test server writes its file on request. Then the check of the main menu runs once here.
        if (!accepted.Result || !new Uri(ReportMod.Current.Server).IsLoopback) yield break;
        using (var client = new System.Net.Http.HttpClient())
        {
            var hourly = client.GetAsync(ReportMod.Current.Server + "/hourly");
            while (!hourly.IsCompleted) yield return 1;
        }
        var menu = AccessTools.Inner(typeof(ReportInbox), "MainMenu");
        var once = AccessTools.Method(menu, "Postfix");
        var done = AccessTools.Field(menu, "done");
        end = Time.realtimeSinceStartup + 20;
        // The real main menu passed before the first report.
        done.SetValue(null, false);
        AccessTools.Field(typeof(ReportInbox), "check").SetValue(null, null);
        while (Time.realtimeSinceStartup < end && !(bool)done.GetValue(null)) { once.Invoke(null, null); yield return 1; }
        yield return 8;
        window = Panel("ReplyWindow");
        string shown = window == null ? "no window" : (string)AccessTools.Field(typeof(ReplyWindow), "text").GetValue(window);
        Check("report-reply", window != null && OnScreen(window.windowRect) && shown.Contains("1.3.0") && shown.Contains("Which output cell"), shown);
        if (window == null) yield break;
        Shot("report-reply", window.windowRect);
        yield return 5;
        window.Close(false);
    }
}
