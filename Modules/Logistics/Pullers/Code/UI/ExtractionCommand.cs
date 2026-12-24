using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

[StaticConstructorOnStartup]
internal static class ExtractionIcons
{
    internal static readonly Texture2D Command = ContentFinder<Texture2D>.Get("Transit/ExtractionCommand");
    internal static readonly Texture2D Work = ContentFinder<Texture2D>.Get("Transit/ExtractionWork");
    internal static readonly Texture2D Portion = ContentFinder<Texture2D>.Get("Transit/ExtractionPortion");
    internal static readonly Texture2D Forbidden = ContentFinder<Texture2D>.Get("Transit/ExtractionForbidden");
}

internal sealed class ExtractionCommand : Command
{
    private readonly Building_ItemPuller owner;
    private Rect anchor;

    internal ExtractionCommand(Building_ItemPuller puller)
    {
        owner = puller;
        defaultLabel = ExtractionWindow.T("Title");
        defaultDesc = ExtractionWindow.T("Tip");
        icon = ExtractionIcons.Command;
    }

    public override bool GroupsWith(Gizmo other) => other is ExtractionCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    private static IEnumerable<Building_ItemPuller> SelectedPullers() =>
        Find.Selector.SelectedObjects.OfType<Building_ItemPuller>()
            .Where(p => p.Spawned && p.Map == Find.CurrentMap && p.Faction == Faction.OfPlayer);

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override GizmoResult GizmoOnGUI(Vector2 loc, float maxWidth, GizmoRenderParms parms)
    {
        var result = base.GizmoOnGUI(loc, maxWidth, parms);
        if (Event.current.type != EventType.Repaint) return result;

        int active = 0, total = 0;
        foreach (var puller in SelectedPullers())
        {
            total++;
            if (puller.ExtractionEnabled) active++;
        }
        if (total == 0)
        {
            total = 1;
            active = owner.ExtractionEnabled ? 1 : 0;
        }
        var mark = new Rect(loc.x + GetWidth(maxWidth) - 24f, loc.y, 24f, 24f);
        if (active == 0 || active == total)
            GUI.DrawTexture(mark, active == 0 ? Widgets.CheckboxOffTex : Widgets.CheckboxOnTex);
        else
        {
            Widgets.DrawBoxSolid(new Rect(mark.x + 4, mark.y + 9, 16, 6), Color.black);
            Widgets.DrawBoxSolid(new Rect(mark.x + 5, mark.y + 10, 14, 4), new Color(1, .8f, .47f));
        }
        return result;
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<ExtractionWindow>() is { } current)
        {
            current.Close();
            return;
        }
        var machines = SelectedPullers().ToList();
        if (!machines.Contains(owner)) return;
        Find.WindowStack.WindowOfType<RouteWindow>()?.Close(false);
        base.ProcessInput(ev);
        Find.WindowStack.Add(new ExtractionWindow(machines, anchor));
    }
}

internal sealed class ExtractionWindow : Window
{
    internal static string T(string name) => ("RFE_Extraction_" + name).Translate().ToString();

    private enum Rule { Work, Portion, Forbidden }
    private static Color Tone(int value) => new((value >> 16) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);
    private static readonly Color Paper = Tone(0xF0F5F7), Muted = Tone(0xB3C9D6),
        Mint = Tone(0x73E8CA), Gold = Tone(0xFFCD68), Line = Tone(0x4C6474),
        Panel = Tone(0x19262F), Slate = Tone(0x273945), Active = Tone(0x28594F),
        Hover = Tone(0x395264), WarnActive = Tone(0x59492C);
    private const float PanelWidth = 406f, PanelHeight = 191f;

    private readonly List<Building_ItemPuller> machines;
    private readonly Map map;
    private readonly int selectedCount;
    private readonly Rect anchor;
    private readonly Dictionary<string, Rect> hits = [];

    internal ExtractionWindow(List<Building_ItemPuller> pullers, Rect rect)
    {
        machines = pullers;
        map = pullers[0].Map;
        selectedCount = Find.Selector.SelectedObjects.Count;
        anchor = rect;
        doWindowBackground = drawShadow = preventCameraMotion = closeOnAccept = false;
        soundAppear = null;
    }

    private bool IsCurrentSelection => map == Find.CurrentMap && WorldRendererUtility.DrawingMap &&
        selectedCount == Find.Selector.SelectedObjects.Count &&
        machines.All(p => p.Spawned && p.Faction == Faction.OfPlayer && p.Map == map && Find.Selector.IsSelected(p));

    protected override void SetInitialSizeAndPosition()
    {
        var x = Mathf.Clamp(anchor.center.x - PanelWidth * .52f, 4, Mathf.Max(4, UI.screenWidth - PanelWidth - 4));
        var y = Mathf.Clamp(anchor.y - PanelHeight - 8, 4, Mathf.Max(4, UI.screenHeight - PanelHeight - 4));
        windowRect = new Rect(x, y, PanelWidth, PanelHeight);
    }

    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        SetInitialSizeAndPosition();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!IsCurrentSelection) Close(false);
    }

    public override void OnCancelKeyPressed()
    {
        Event.current.Use();
        Close();
    }

    private static bool Get(Building_ItemPuller puller, Rule rule) => rule switch
    {
        Rule.Work => puller.ExtractionEnabled,
        Rule.Portion => puller.TakeSingleItems,
        _ => puller.ExtractForbidden
    };

    private static void Set(Building_ItemPuller puller, Rule rule, bool value)
    {
        switch (rule)
        {
            case Rule.Work: puller.ExtractionEnabled = value; break;
            case Rule.Portion: puller.TakeSingleItems = value; break;
            case Rule.Forbidden: puller.ExtractForbidden = value; break;
        }
    }

    public override void ExtraOnGUI()
    {
        if (IsCurrentSelection && Event.current.type == EventType.MouseDown &&
            Event.current.button == 0 && windowRect.Contains(Event.current.mousePosition) &&
            Find.WindowStack.GetsInput(this))
            DoWindowContents(windowRect);
    }

    public override void WindowOnGUI()
    {
        if (IsCurrentSelection && Event.current.type == EventType.Repaint)
            DoWindowContents(windowRect);
    }

    private void Button(string key, Rect rect, string label, bool selected, bool warning = false)
    {
        hits[key] = rect;
        bool hot = rect.Contains(Event.current.mousePosition);
        var chosen = warning ? Gold : Mint;
        var fill = selected ? warning ? WarnActive : Active : hot ? Hover : Slate;
        Widgets.DrawBoxSolidWithOutline(rect, fill, selected ? chosen : hot ? Paper : Line);
        Label(rect, label, selected ? chosen : Paper, TextAnchor.MiddleCenter);
    }

    private static void Label(Rect rect, string text, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        Text.Anchor = alignment;
        GUI.color = color;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
    }

    private void Row(Rule rule, Texture2D glyph, string label, string first, bool firstValue, string second, float y)
    {
        float x = windowRect.x + 13;
        int n = machines.Count(p => Get(p, rule));
        bool mixed = n > 0 && n < machines.Count;
        GUI.DrawTexture(new Rect(x, y + 5, 24, 24), glyph);
        float textY = mixed ? y - 1 : y;
        Label(new Rect(x + 30, textY, 123, mixed ? 20 : 32), label, Paper);
        if (mixed)
        {
            Text.Font = GameFont.Tiny;
            var name = rule == Rule.Work ? ("RFE_Extraction_MixedWork".Translate(n, machines.Count)).ToString() : T("Mixed");
            Label(new Rect(x + 30, y + 17, 123, 16), name, Gold);
            Text.Font = GameFont.Small;
        }
        var prefix = rule.ToString() + "-";
        float start = x + 153;
        float width = (windowRect.width - 179) / 2f;
        bool firstSelected = firstValue ? n == machines.Count : n == 0;
        bool secondSelected = firstValue ? n == 0 : n == machines.Count;
        Button(prefix + firstValue, new Rect(start, y, width, 32), first, firstSelected);
        Button(prefix + !firstValue, new Rect(start + width + 4, y, width, 32), second, secondSelected, rule == Rule.Forbidden);
    }

    private void Draw()
    {
        hits.Clear();
        var r = windowRect;
        Widgets.DrawBoxSolidWithOutline(r.ExpandedBy(2), Tone(0x101B23), Tone(0x101B23));
        Widgets.DrawBoxSolidWithOutline(r, Panel, Line);
        Widgets.DrawBoxSolid(new Rect(r.x + 1, r.y + 1, r.width - 2, 35), Tone(0x243642));
        var title = T("Title") + (machines.Count > 1 ? " ×" + machines.Count : "");
        Label(new Rect(r.x + 13, r.y + 2, r.width - 65, 32), title, Paper);
        Button("close", new Rect(r.xMax - 38, r.y + 5, 29, 26), "×", false);
        Row(Rule.Work, ExtractionIcons.Work, T("Work"), T("Off"), false, T("On"), r.y + 44);
        Row(Rule.Portion, ExtractionIcons.Portion, T("Portion"), T("Single"), true, T("Stack"), r.y + 82);
        Row(Rule.Forbidden, ExtractionIcons.Forbidden, T("Forbidden"), T("Skip"), false, T("Take"), r.y + 120);
        if (machines.Any(p => p.ExtractForbidden))
        {
            Text.Font = GameFont.Tiny;
            Label(new Rect(r.x + 13, r.y + 155, r.width - 26, 28), T("Unforbid"), Muted);
            Text.Font = GameFont.Small;
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        var ev = Event.current;
        if (ev.type == EventType.MouseDown)
        {
            var hit = hits.FirstOrDefault(pair => pair.Value.Contains(ev.mousePosition)).Key;
            ev.Use();
            if (hit == "close") Close();
            else if (hit != null)
            {
                foreach (Rule rule in System.Enum.GetValues<Rule>())
                {
                    if (hit == rule + "-True" || hit == rule + "-False")
                    {
                        bool value = hit.EndsWith("True", System.StringComparison.Ordinal);
                        foreach (var puller in machines) Set(puller, rule, value);
                        break;
                    }
                }
            }
            return;
        }
        if (ev.type != EventType.Repaint) return;
        var font = Text.Font;
        var alignment = Text.Anchor;
        var color = GUI.color;
        var wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            GUI.color = Color.white;
            Draw();
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = alignment;
            Text.WordWrap = wrap;
            GUI.color = color;
        }
    }
}
