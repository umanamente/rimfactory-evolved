using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

internal static class SignalDefaults
{
    private static Dictionary<SignalGroup, int> choices = [];

    internal static int Choices(SignalGroup group) => choices.GetValueOrDefault(group);
    internal static SignalMode ModeFor(SignalGroup group, MachineIssue issue) =>
        SignalPolicy.Resolve(group, issue, Choices(group), 0);

    internal static void SetMode(SignalGroup group, MachineIssue issue, SignalMode mode)
    {
        int value = SignalPolicy.WithOverride(Choices(group), issue, mode);
        if (value == 0) choices.Remove(group);
        else choices[group] = value;
    }

    internal static void Reset() => choices.Clear();

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref choices, "rfeSignalDefaults", LookMode.Value, LookMode.Value);
        choices ??= [];
    }
}

internal static class SignalSettingsWidgets
{
    internal static string ModeLabel(SignalMode mode) => ("RFE.Signal.Mode." + mode).Translate();
    internal static string IssueLabel(MachineIssue issue, SignalGroup group = SignalGroup.None) =>
        (group == SignalGroup.Conveyors && issue == MachineIssue.Link
            ? "RFE_Tunnel_LinkName" : "RFE.Signal.Name." + issue).Translate();

    private static Color ModeColor(SignalMode mode) => mode switch
    {
        SignalMode.Steady => new Color(.96f, .80f, .35f),
        SignalMode.Pulse => new Color(1f, .48f, .48f),
        _ => new Color(.75f, .75f, .75f)
    };

    internal static string ColoredMode(SignalMode mode) => ModeLabel(mode).Colorize(ModeColor(mode));

    internal static void Choose(Rect rect, SignalMode current, Action<SignalMode> select, string label = null,
        string inherited = null)
    {
        if (!Widgets.ButtonText(rect, label ?? ColoredMode(current))) return;
        var options = new List<FloatMenuOption>();
        foreach (var mode in new[] { SignalMode.Off, SignalMode.Steady, SignalMode.Pulse })
            options.Add(new FloatMenuOption(ColoredMode(mode), () => select(mode)));
        if (inherited != null)
            options.Add(new FloatMenuOption(inherited, () => select(SignalMode.Default)));
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

internal sealed class MachineSignalWindow : Window
{
    private readonly CompSignalCallout settings;

    internal MachineSignalWindow(CompSignalCallout settings)
    {
        this.settings = settings;
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 590),
        Mathf.Min(UI.screenHeight - 16, 220 + SignalPolicy.Rules(settings.Group).Length * 38 +
            (settings.HasNativePanel ? 45 : 0)));

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 40, 32), "RFE.Signal.Settings".Translate());
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(0, 36, inRect.width, 28), settings.parent.LabelCap);
        bool show = !settings.Muted;
        Widgets.CheckboxLabeled(new Rect(0, 70, inRect.width, 30), "RFE.Signal.Show".Translate(), ref show);
        settings.Muted = !show;

        float y = 109;
        foreach (var rule in SignalPolicy.Rules(settings.Group))
        {
            var issue = rule.Issue;
            if (!settings.Supports(issue)) continue;
            var selected = settings.Override(issue);
            var inherited = SignalDefaults.ModeFor(settings.Group, issue);
            var effective = selected == SignalMode.Default ? inherited : selected;
            var label = selected == SignalMode.Default
                ? "RFE.Signal.Inherited".Translate(SignalSettingsWidgets.ColoredMode(effective)).ToString()
                : SignalSettingsWidgets.ColoredMode(effective);
            Widgets.Label(new Rect(0, y, inRect.width * .50f, 30), SignalSettingsWidgets.IssueLabel(issue, settings.Group));
            SignalSettingsWidgets.Choose(new Rect(inRect.width * .51f, y, inRect.width * .49f, 31),
                effective, mode => settings.SetMode(issue, mode), label,
                "RFE.Signal.Inherited".Translate(SignalSettingsWidgets.ColoredMode(inherited)));
            y += 38;
        }

        if (settings.HasNativePanel)
        {
            bool callout = settings.ExtraCallout;
            Widgets.CheckboxLabeled(new Rect(0, y + 8, inRect.width, 30), "RFE.Signal.Callout".Translate(), ref callout);
            settings.ExtraCallout = callout;
            y += 40;
        }

        if (Widgets.ButtonText(new Rect(0, y + 12, inRect.width, 32), "RFE.Signal.Restore".Translate()))
            settings.Reset();
    }
}

internal sealed class SignalMatrixWindow : Window
{
    private static readonly SignalGroup[] Groups = Array.FindAll(Enum.GetValues<SignalGroup>(), g => g != SignalGroup.None);
    private static readonly MachineIssue[] MainIssues = [MachineIssue.Ingredients, MachineIssue.Output, MachineIssue.Full];
    private const float HeaderHeight = 48;
    private Vector2 scroll;

    internal SignalMatrixWindow()
    {
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 1120), Mathf.Min(UI.screenHeight - 16, 820));

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 44, 38), "RFE.Signal.Matrix".Translate());
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(0, 43, inRect.width, 42), "RFE.Signal.MatrixDesc".Translate());

        float tableWidth = inRect.width - 18;
        float nameWidth = tableWidth * .28f;
        float modeWidth = tableWidth * .135f;
        float otherX = nameWidth + 3 * modeWidth;
        float otherWidth = tableWidth - otherX;
        float height = 0;
        foreach (var group in Groups) height += RowHeight(group);

        float headerY = 92;
        Widgets.DrawBoxSolid(new Rect(0, headerY, tableWidth, HeaderHeight), new Color(.19f, .22f, .25f));
        Center(new Rect(4, headerY, nameWidth - 8, HeaderHeight), "RFE.Signal.Device".Translate());
        for (int i = 0; i < MainIssues.Length; i++)
            Center(new Rect(nameWidth + i * modeWidth + 3, headerY, modeWidth - 6, HeaderHeight),
                SignalSettingsWidgets.IssueLabel(MainIssues[i]));
        Center(new Rect(otherX, headerY, otherWidth, HeaderHeight), "RFE.Signal.Other".Translate());

        var body = new Rect(0, headerY + HeaderHeight, inRect.width, inRect.height - headerY - HeaderHeight - 47);
        Widgets.BeginScrollView(body, ref scroll, new Rect(0, 0, tableWidth, height));
        float y = 0;
        for (int row = 0; row < Groups.Length; row++)
        {
            var group = Groups[row];
            var rules = SignalPolicy.Rules(group);
            float rowHeight = RowHeight(group);
            if (row % 2 == 0) Widgets.DrawBoxSolid(new Rect(0, y, tableWidth, rowHeight), new Color(.18f, .20f, .22f));
            Center(new Rect(8, y + 2, nameWidth - 16, rowHeight - 4), ("RFE.Signal.Group." + group).Translate(), TextAnchor.MiddleLeft);
            for (int col = 0; col < MainIssues.Length; col++)
            {
                var issue = MainIssues[col];
                var cell = new Rect(nameWidth + col * modeWidth + 3, y + (rowHeight - 31) / 2, modeWidth - 6, 31);
                if (Array.Exists(rules, rule => rule.Issue == issue))
                    ChooseDefault(cell, group, issue);
                else Center(cell, "—");
            }

            float otherY = y + 3;
            foreach (var rule in rules)
            {
                var issue = rule.Issue;
                if (Array.IndexOf(MainIssues, issue) >= 0) continue;
                var cell = new Rect(otherX + 4, otherY, otherWidth - 8, 32);
                var mode = SignalDefaults.ModeFor(group, issue);
                var label = SignalSettingsWidgets.IssueLabel(issue, group) + " · " + SignalSettingsWidgets.ColoredMode(mode);
                ChooseDefault(cell, group, issue, label);
                otherY += 35;
            }
            if (otherY == y + 3) Center(new Rect(otherX, y, otherWidth, rowHeight), "—");
            y += rowHeight;
        }
        Widgets.EndScrollView();
        if (Widgets.ButtonText(new Rect(0, inRect.height - 35, Mathf.Min(300, inRect.width), 32), "RFE.Signal.Restore".Translate()))
            SignalDefaults.Reset();
        if (Widgets.ButtonText(new Rect(inRect.width - 120, inRect.height - 35, 120, 32), "Close".Translate()))
            Close();
    }

    private static void ChooseDefault(Rect cell, SignalGroup group, MachineIssue issue, string label = null) =>
        SignalSettingsWidgets.Choose(cell, SignalDefaults.ModeFor(group, issue),
            mode => SignalDefaults.SetMode(group, issue, mode), label,
            "RFE.Signal.Inherited".Translate(SignalSettingsWidgets.ColoredMode(SignalPolicy.DefaultMode(group, issue))));

    private static float RowHeight(SignalGroup group)
    {
        int count = 0;
        foreach (var rule in SignalPolicy.Rules(group))
            if (Array.IndexOf(MainIssues, rule.Issue) < 0) count++;
        return Mathf.Max(48, count * 35 + 6);
    }

    private static void Center(Rect rect, string label, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var previous = Text.Anchor;
        Text.Anchor = anchor;
        Widgets.Label(rect, label);
        Text.Anchor = previous;
    }
}
