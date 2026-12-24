using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

internal sealed class DroneControlWindow : Window
{
    internal static string T(string key) => ("RFE_DroneControl_" + key).Translate().ToString();

    private enum Scope { Group, Map, Selection }
    private const float PreferredWidth = 574;
    private const float HeaderHeight = 31;
    private const float ListHeaderHeight = 25;
    private const float RowHeight = 48;
    private const float Gap = 7;
    private const float MapHeight = 57;
    private const float AssignmentHeight = 28;
    private const float GroupShortcutHeight = 69;
    private const float WindowMargins = 36;

    private static Color Tone(int rgb) => new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    private static readonly Color Paper = Tone(0xF0F5F7), Sub = Tone(0xB3C9D6), Line = Tone(0x4C6474),
        Slate = Tone(0x273945), Header = Tone(0x243642), Panel = Tone(0x19262F),
        Red = Tone(0xF5786E), Green = Tone(0x78E18E), Gold = Tone(0xFFCC79),
        Mint = Tone(0x7BE5C9), MapFill = Tone(0x303532), LocalFill = Tone(0x223A3C),
        Hover = Tone(0x395264), Muted = Tone(0x657C88);
    private static readonly Color[] GroupColors = [
        Tone(0x87C8DB), Tone(0xC1D66D), Tone(0xD8A2ED),
        Tone(0xF0BD80), Tone(0x91D3A5), Tone(0xA2AEE6)
    ];

    private readonly List<Building_DroneStation> selection;
    private readonly Map map;
    private readonly DroneStationGroups registry;
    private readonly int selectionCount;
    private readonly Rect anchor;
    private List<Building_DroneStation> stations = [];
    private readonly Dictionary<string, List<Building_DroneStation>> grouped = new(StringComparer.Ordinal);
    private Vector2 scroll;
    private int lastRefresh;

    internal DroneControlWindow(List<Building_DroneStation> selected, Rect button)
    {
        selection = selected;
        map = selected[0].Map;
        registry = map.GetComponent<DroneStationGroups>();
        selectionCount = Find.Selector.SelectedObjects.Count;
        anchor = button;
        doCloseX = false;
        closeOnAccept = false;
        preventCameraMotion = false;
        absorbInputAroundWindow = false;
        soundAppear = null;
        Refresh();
    }

    private bool IsCurrentSelection => map == Find.CurrentMap && WorldRendererUtility.DrawingMap &&
        selectionCount == Find.Selector.SelectedObjects.Count &&
        selection.All(station => registry.IsOwned(station) && Find.Selector.IsSelected(station));

    private string SharedGroup
    {
        get
        {
            var name = selection[0].DroneGroup;
            return name != null && selection.All(station => station.DroneGroup == name) ? name : null;
        }
    }

    private float LocalHeight => SharedGroup == null ? AssignmentHeight + RowHeight + 14 : GroupShortcutHeight + RowHeight + 14;
    private float FixedHeight => HeaderHeight + Gap + ListHeaderHeight + 2 + Gap + MapHeight + Gap + LocalHeight;
    private float NaturalListHeight => Math.Max(1, registry.Names.Count) * RowHeight;

    public override Vector2 InitialSize
    {
        get
        {
            float available = anchor.y > 150 ? anchor.y - 10 : UI.screenHeight - 72;
            float limit = Math.Min(UI.screenHeight - 10, Math.Max(available, WindowMargins + FixedHeight + RowHeight));
            return new(Math.Min(PreferredWidth, UI.screenWidth - 10),
                Math.Min(limit, WindowMargins + FixedHeight + NaturalListHeight));
        }
    }

    protected override void SetInitialSizeAndPosition()
    {
        var size = InitialSize;
        windowRect = new Rect(
            Mathf.Clamp(anchor.center.x - size.x * .52f, 5, Mathf.Max(5, UI.screenWidth - size.x - 5)),
            Mathf.Clamp(anchor.y - size.y - 7, 5, Mathf.Max(5, UI.screenHeight - size.y - 5)),
            size.x, size.y);
    }

    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        SetInitialSizeAndPosition();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!IsCurrentSelection)
        {
            Close(false);
            return;
        }
        if (Time.frameCount - lastRefresh < 20) return;

        var previousSize = InitialSize;
        Refresh();
        if (previousSize != InitialSize) SetInitialSizeAndPosition();
    }

    private void Refresh()
    {
        stations = registry.Stations();
        grouped.Clear();
        foreach (var station in stations)
        {
            var group = station.DroneGroup;
            if (group == null) continue;
            if (!grouped.TryGetValue(group, out var members))
                grouped[group] = members = [];
            members.Add(station);
        }
        lastRefresh = Time.frameCount;
    }

    private IReadOnlyList<Building_DroneStation> Targets(Scope scope, string group = null) => scope switch
    {
        Scope.Selection => selection,
        Scope.Map => stations,
        _ => group != null && grouped.TryGetValue(group, out var members) ? members : Array.Empty<Building_DroneStation>()
    };

    private void SetLockdown(Scope scope, string group, bool blocked)
    {
        if (!IsCurrentSelection) return;
        Refresh();
        registry.SetLockdown(Targets(scope, group), blocked);
    }

    private void Assign(string name)
    {
        if (!IsCurrentSelection) return;
        registry.Assign(selection, name);
        Refresh();
        SetInitialSizeAndPosition();
    }

    private bool CreateAndAssign(string name)
    {
        if (!IsCurrentSelection || !registry.TryCreate(name, out var canonical)) return false;
        Assign(canonical);
        return true;
    }

    private void ShowAssignmentMenu()
    {
        Refresh();
        var options = new List<FloatMenuOption>();
        foreach (var name in registry.Names)
        {
            var members = Targets(Scope.Group, name);
            options.Add(new FloatMenuOption(name + "  ·  " + members.Count, () => Assign(name)));
        }
        options.Add(new FloatMenuOption(T("Ungrouped"), () => Assign(null)));
        options.Add(new FloatMenuOption(T("NewGroup"), () =>
            Find.WindowStack.Add(new DroneGroupNameDialog(CreateAndAssign))));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void Label(Rect r, string value, Color color, GameFont font = GameFont.Small,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var oldColor = GUI.color;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        GUI.color = color;
        Text.Font = font;
        Text.Anchor = alignment;
        Widgets.Label(r, value.Truncate(r.width));
        GUI.color = oldColor;
        Text.Font = oldFont;
        Text.Anchor = oldAnchor;
    }

    private static void Box(Rect r, Color fill, Color stroke) => Widgets.DrawBoxSolidWithOutline(r, fill, stroke);

    private void Button(Rect r, string label, bool enabled, Action run, Texture2D icon = null, Color? tint = null)
    {
        bool hovered = enabled && Mouse.IsOver(r);
        var tone = enabled ? tint ?? Paper : Muted;
        Box(r, hovered ? Hover : Slate, hovered ? Paper : Line);
        if (icon != null)
        {
            var old = GUI.color;
            GUI.color = enabled ? Color.white : new Color(1, 1, 1, .4f);
            GUI.DrawTexture(new Rect(r.x + 8, r.center.y - 10, 20, 20), icon);
            GUI.color = old;
        }
        var text = new Rect(r.x + (icon == null ? 4 : 31), r.y, r.width - (icon == null ? 8 : 35), r.height);
        Label(text, label, tone, GameFont.Small, TextAnchor.MiddleCenter);

        // RimWorld routes clicks inside GUI windows before ExtraOnGUI runs.
        // A scrolled-out row must not capture presses on another part of the window.
        bool insideScroll = Widgets.mouseOverScrollViewStack.Count == 0 || Widgets.mouseOverScrollViewStack.Peek();
        if (enabled && insideScroll && Event.current.button == 0 && Find.WindowStack.GetsInput(this) && Widgets.ButtonInvisible(r)) run();
    }

    private Color GroupColor(string name)
    {
        int index = 0;
        foreach (var candidate in registry.Names)
        {
            if (candidate == name) return GroupColors[index % GroupColors.Length];
            index++;
        }
        return Sub;
    }

    private string Status(Scope scope, IReadOnlyList<Building_DroneStation> list, int blocked)
    {
        if (list.Count == 0) return T("Empty");
        if (scope == Scope.Selection && list.Count == 1)
            return blocked == 0 ? T("Allowed") : T("Blocked");
        return "RFE_DroneControl_Count".Translate(blocked, list.Count).ToString();
    }

    private void DrawRow(Rect r, Scope scope, string title, string group = null, bool shortcut = false)
    {
        var list = Targets(scope, group);
        int blocked = list.Count(station => station.RecallBlocked);
        float w = Math.Min(172f, (r.width - 122f) / 2f);
        float labelWidth = r.width - 2 * w - Gap * 2;
        float x = r.x;
        Color titleColor = scope == Scope.Map ? Gold : scope == Scope.Selection ? Mint : Paper;

        if (scope == Scope.Group)
        {
            Widgets.DrawBoxSolid(new Rect(x + 2, r.y + 11, 7, 7), GroupColor(group));
            x += 14;
            labelWidth -= 14;
        }

        float actionY = r.center.y - 17;
        Label(new Rect(x, r.y + 1, labelWidth - 3, 20), title, titleColor);
        TooltipHandler.TipRegion(new Rect(x, r.y + 1, labelWidth - 3, 20), title);
        Label(new Rect(x, r.y + 21, labelWidth - 3, 17), Status(scope, list, blocked), Sub, GameFont.Tiny);

        if (shortcut) Button(new Rect(x, r.y + 41, labelWidth - 3, 23), T("Assign"), true, ShowAssignmentMenu);

        var recall = new Rect(r.xMax - 2 * w - Gap, actionY, w, 34);
        var permit = new Rect(r.xMax - w, actionY, w, 34);
        Button(recall, T("Recall"), blocked < list.Count, () => SetLockdown(scope, group, true), DroneControlIcons.Recall, Red);
        Button(permit, T("Permit"), blocked > 0, () => SetLockdown(scope, group, false), DroneControlIcons.Permit, Green);
        TooltipHandler.TipRegion(recall, T("RecallTip"));
        TooltipHandler.TipRegion(permit, T("PermitTip"));
    }

    private void DrawGroupList(Rect rect)
    {
        var names = registry.Names;
        Box(rect, Panel, Line);
        Widgets.DrawBoxSolid(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, ListHeaderHeight - 1), Header);
        Label(new Rect(rect.x + 9, rect.y + 1, rect.width - 70, ListHeaderHeight), T("Groups"), Paper);
        Label(new Rect(rect.xMax - 50, rect.y + 1, 42, ListHeaderHeight), names.Count.ToString(), Sub,
            GameFont.Tiny, TextAnchor.MiddleRight);

        var listRect = new Rect(rect.x + 8, rect.y + ListHeaderHeight, rect.width - 16, rect.height - ListHeaderHeight - 2);
        if (names.Count == 0)
        {
            Label(listRect, T("NoGroups"), Sub);
            return;
        }

        bool overflow = names.Count * RowHeight > listRect.height + .5f;
        if (overflow)
        {
            var view = new Rect(0, 0, listRect.width - 17, names.Count * RowHeight);
            scroll.y = Mathf.Clamp(scroll.y, 0, view.height - listRect.height);
            Widgets.BeginScrollView(listRect, ref scroll, view);
            DrawGroups(view, names);
            Widgets.EndScrollView();
        }
        else
        {
            scroll = Vector2.zero;
            DrawGroups(listRect, names);
        }
    }

    private void DrawGroups(Rect rect, IReadOnlyList<string> names)
    {
        for (int i = 0; i < names.Count; i++)
        {
            var row = new Rect(rect.x + 2, rect.y + i * RowHeight, rect.width - 4, RowHeight);
            DrawRow(row, Scope.Group, names[i], names[i]);
            if (i < names.Count - 1)
                Widgets.DrawBoxSolid(new Rect(row.x, row.yMax - 1, row.width, 1), Line);
        }
    }

    private void DrawLocal(Rect rect)
    {
        Box(rect, LocalFill, Tone(0x628F84));
        Widgets.DrawBoxSolid(new Rect(rect.x + 1, rect.y + 1, 3, rect.height - 2), Mint);
        var body = rect.ContractedBy(6);
        var name = SharedGroup;
        float y = body.y;

        if (name != null)
        {
            DrawRow(new Rect(body.x, y, body.width, GroupShortcutHeight), Scope.Group,
                "RFE_DroneControl_GroupName".Translate(name).ToString(), name, true);
            y += GroupShortcutHeight;
        }
        else
        {
            string status = selection.Any(station => station.DroneGroup != null) ? T("MixedGroups") : T("Ungrouped");
            Label(new Rect(body.x + 4, y, body.width - 166, 24), status, Sub, GameFont.Tiny);
            Button(new Rect(body.xMax - 160, y, 160, 24), T("Assign"), true, ShowAssignmentMenu);
            y += AssignmentHeight;
        }

        Widgets.DrawBoxSolid(new Rect(body.x + 1, y, body.width - 2, 1), Line);
        var title = selection.Count == 1 ? T("ThisStation") :
            T("Selected") + " ×" + selection.Count;
        DrawRow(new Rect(body.x + 2, y + 1, body.width - 4, RowHeight), Scope.Selection, title);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!IsCurrentSelection) return;
        var font = Text.Font;
        var anchor = Text.Anchor;
        var color = GUI.color;
        var wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            float x = inRect.x, y = inRect.y, width = inRect.width, height = inRect.height;
            Label(new Rect(x + 3, y, width - 40, HeaderHeight), T("Title"), Paper, GameFont.Medium);
            Button(new Rect(x + width - 31, y + 2, 29, 26), "×", true, () => Close());
            y += HeaderHeight + Gap;

            float groupHeight = Math.Max(ListHeaderHeight + RowHeight + 2,
                Math.Min(ListHeaderHeight + NaturalListHeight + 2, height - FixedHeight + ListHeaderHeight + 2));
            DrawGroupList(new Rect(x, y, width, groupHeight));
            y += groupHeight + Gap;

            var mapBox = new Rect(x, y, width, MapHeight);
            Box(mapBox, MapFill, Tone(0x8B7757));
            Widgets.DrawBoxSolid(new Rect(mapBox.x + 1, mapBox.y + 1, 3, mapBox.height - 2), Gold);
            DrawRow(mapBox.ContractedBy(5), Scope.Map, T("Map"));
            y += MapHeight + Gap;

            DrawLocal(new Rect(x, y, width, LocalHeight));
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = anchor;
            GUI.color = color;
            Text.WordWrap = wrap;
        }
    }
}

internal sealed class DroneGroupNameDialog : Window
{
    private readonly Func<string, bool> create;
    private string name = "";
    private bool invalid;

    internal DroneGroupNameDialog(Func<string, bool> onCreate)
    {
        create = onCreate;
        doCloseX = true;
        closeOnAccept = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(365, 172);

    private static Rect SubmitRect(float contentWidth) => new(contentWidth - 125, 100, 125, 32);

    public override void OnAcceptKeyPressed()
    {
        Event.current.Use();
        Submit();
    }

    private void Submit()
    {
        if (create(name)) Close();
        else invalid = true;
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 40, 32), DroneControlWindow.T("NewGroup"));
        Text.Font = GameFont.Small;
        var value = Widgets.TextField(new Rect(0, 38, inRect.width, 30), name, 30);
        if (value != name) invalid = false;
        name = value;
        if (invalid)
            Widgets.Label(new Rect(0, 70, inRect.width, 26), DroneControlWindow.T("InvalidName"));

        if (Widgets.ButtonText(SubmitRect(inRect.width), DroneControlWindow.T("Create"))) Submit();
    }
}
