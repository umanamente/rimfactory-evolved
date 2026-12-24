using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactoryEvolved.CoreProvider;

namespace RimFactoryEvolved.Conflict;

internal sealed class ConflictWindow : Window
{
    private readonly bool revived;
    private readonly bool lite;
    private readonly bool commandLine = SwitchPlan.UsesCommandLine(Environment.GetCommandLineArgs());
    private ModProfile profile;
    private Page_ModsConfig manager;
    private Vector2 scroll;
    private string notice;
    private bool busy;
    private bool saved;

    internal ConflictWindow(bool revived, bool lite)
    {
        this.revived = revived;
        this.lite = lite;
        layer = WindowLayer.Dialog;
        absorbInputAroundWindow = forcePause = preventSave = true;
        closeOnAccept = closeOnCancel = closeOnClickedOutside = doCloseButton = doCloseX = false;
        CheckProfile(out _);
    }

    public override Vector2 InitialSize =>
        new(Math.Min(UI.screenWidth - 24, 620),
            Math.Min(UI.screenHeight - 24, (lite ? 304 : 390) + (notice == null ? 0 : 60)));

    public override bool OnCloseRequest() => false;

    private static bool InMenu => GenScene.InEntryScene && Current.ProgramState == ProgramState.Entry &&
                                  Current.Game == null && Find.WindowStack != null;

    private static string T(string key) => ("RFE.Conflict." + key).Translate();

    private static IEnumerable<string> LoadedIds =>
        LoadedModManager.RunningModsListForReading.Select(p => p.PackageId);

    private static Package Describe(ModMetaData mod) => mod == null ? null :
        new Package(mod.PackageId, mod.PackageIdNonUnique, mod.Name,
            mod.Dependencies.Select(d => new Requirement(d.packageId, d.alternativePackageIds)).ToArray(),
            mod.LoadBefore.Concat(mod.ForceLoadBefore).ToArray(),
            mod.LoadAfter.Concat(mod.ForceLoadAfter).ToArray(), mod.IncompatibleWith);

    private bool CheckProfile(out Package[] mods)
    {
        mods = null;
        notice = null;
        if (!InMenu)
            notice = T("OutsideMenu");
        else if (commandLine)
            notice = T("CommandLine");
        else if (!lite)
        {
            try
            {
                profile ??= new ModProfile(GenFilePaths.ModsConfigFilePath);
                mods = ModsConfig.ActiveModsInLoadOrder.Select(Describe).ToArray();
                if (!profile.Unchanged() || !SwitchPlan.MatchesProfile(mods, LoadedIds, profile.Active))
                    notice = T("Mismatch");
                else
                {
                    var (order, unverified) = SwitchPlan.Blockers(mods);
                    var reasons = new List<string>();
                    if (order.Length > 0)
                        reasons.Add("RFE.Conflict.Order".Translate(string.Join(", ", order)));
                    if (unverified.Length > 0)
                        reasons.Add("RFE.Conflict.Unverified".Translate(string.Join(", ", unverified)));
                    if (reasons.Count > 0)
                        notice = string.Join("\n\n", reasons);
                }
            }
            catch (Exception)
            {
                notice = T("ReadFailed");
            }
        }
        return !lite && revived && notice == null;
    }

    private void DisableRevived()
    {
        if (busy || saved || manager != null || notice != null || LongEventHandler.AnyEventNowOrWaiting)
            return;
        busy = true;
        try
        {
            if (!CheckProfile(out var mods))
                return;
            try
            {
                saved = profile.TrySave(mods, LoadedIds, ModsConfig.SaveFromList, VersionControl.CurrentVersionStringWithRev);
            }
            catch (Exception)
            {
                saved = false;
            }
            if (!saved)
            {
                notice = profile.BackupPath == null ? T("BackupFailed") :
                    "RFE.Conflict.WriteFailed".Translate(profile.BackupPath);
                scroll = Vector2.zero;
                return;
            }

            notice = T("Restarting");
            GenCommandLine.Restart();
        }
        finally
        {
            busy = false;
        }
    }

    private void OpenMods()
    {
        if (!InMenu || busy || saved || manager != null)
            return;
        manager = new Page_ModsConfig();
        Find.WindowStack.Add(manager);
        // PreOpen rebuilds the metadata, so select the fresh instance.
        var id = revived ? Revived : Lite;
        var matches = ModsConfig.ActiveModsInLoadOrder.Where(m => Matches(m?.PackageIdNonUnique, id)).ToList();
        if (matches.Count == 1)
            manager.SelectMod(matches[0]);
    }

    private string Message()
    {
        if (saved || !InMenu)
            return saved ? notice : T("OutsideMenu");

        string text = T(lite ? revived ? "Both" : "Lite" : "Revived");
        if (!lite && notice == null)
            text += "\n\n" + T("QuickSwitch");
        if (notice != null)
            text += "\n\n" + notice;
        return text + "\n\n" + T("BackupSave");
    }

    public override void DoWindowContents(Rect rect)
    {
        if (manager != null && !manager.IsOpen)
        {
            manager = null;
            if (!ModsConfig.ActiveModsInLoadOrder.Select(m => m?.PackageId).SequenceEqual(LoadedIds))
            {
                saved = true;
                notice = T("ManualRestart");
            }
            else
                CheckProfile(out _);
        }

        var font = Text.Font;
        var color = GUI.color;
        try
        {
            Text.Font = GameFont.Medium;
            string title = T(saved ? "TitleRestart" : revived && lite ? "TitleThree" : "Title");
            float heading = Text.CalcHeight(title, rect.width) + 8;
            GUI.color = new Color(1f, 0.83f, 0.52f);
            Widgets.Label(new Rect(0, 0, rect.width, heading), title);
            GUI.color = color;
            Widgets.DrawLineHorizontal(0, heading, rect.width);

            Text.Font = GameFont.Small;
            bool manual = InMenu && !saved;
            bool quick = manual && revived && !lite;
            float bottom = rect.height - 38;
            float top = heading + 14;
            float buttons = quick ? bottom - 54 : bottom;
            string text = Message();
            var body = new Rect(0, top, rect.width, buttons - top - 12);
            float width = body.width - 18;
            var view = new Rect(0, 0, width, Text.CalcHeight(text, width));
            Widgets.BeginScrollView(body, ref scroll, view);
            Widgets.Label(view, text);
            Widgets.EndScrollView();

            if (quick)
            {
                bool enabled = !busy && notice == null;
                GUI.color = enabled ? new Color(0.77f, 1f, 0.81f) : Color.gray;
                bool clicked = Widgets.ButtonText(new Rect(0, buttons, rect.width, 44), T("Disable"), active: enabled);
                GUI.color = color;
                if (enabled && clicked)
                    DisableRevived();
            }

            float half = (rect.width - 10) / 2;
            if (manual && Widgets.ButtonText(new Rect(0, bottom, half, 38), T("Mods")))
                OpenMods();
            float offset = manual ? half + 10 : 0;
            if (Widgets.ButtonText(new Rect(offset, bottom, rect.width - offset, 38), T("Exit")))
                Root.Shutdown();
        }
        finally
        {
            Text.Font = font;
            GUI.color = color;
        }
    }
}
