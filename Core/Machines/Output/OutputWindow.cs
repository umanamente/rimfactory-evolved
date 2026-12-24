using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.Output;

// A transparent game window owns input both on the map and over the gizmos.
// Its lifetime (including pending choices) belongs to this selection only.
internal sealed partial class OutputWindow : Window
{
    private enum Page { Main, More, Sides, Manual, Ports, Review }
    private sealed record Control(Rect Rect, string Label, Action Run, OutputPlan Preview = null,
        string Icon = null, string Subtitle = null, bool Selected = false, bool Link = false);
    private sealed record Tile(Rect Rect, OutputEdge Edge, OutputPlan Plan);
    private sealed record Decision(OutputPlan Source, OutputEdge Edge, int Count, OutputAction First, OutputAction Second);

    private readonly Rect anchor;
    private readonly OutputSelection selection;
    private readonly List<Control> controls = [];
    private readonly List<Tile> tiles = [];
    private readonly Stack<Decision> decisions = new();
    private readonly Dictionary<CompOutputAdjustable, OutputSite> manual = [];
    private readonly List<OutputAction> primary;
    private readonly List<OutputAction> extra;
    private readonly List<CompOutputAdjustable> withPorts;
    private readonly Texture2D model;
    private Rect panel, body;
    private Page page;
    private int offset, manualOffset;
    private CompOutputAdjustable editing;
    private OutputPlan review;
    private string heading;
    private bool showAllCaption;
    private bool Local => page == Page.Sides;
    private bool Pinned => decisions.Count != 0;
    private const float Width = 398f;
    private const float RowHeight = 43f;
    private const float Pad = 12f;

    protected override void SetInitialSizeAndPosition() => windowRect = panel;

    // Handle map clicks before the map selector starts a drag. The grid and
    // the map markers share screen coordinates, outside the panel's clip.
    public override void ExtraOnGUI()
    {
        if (Event.current.type == EventType.MouseDown && Find.WindowStack.GetsInput(this))
            DoWindowContents(panel);
    }

    public override void WindowOnGUI()
    {
        if (Event.current.type == EventType.Repaint) DoWindowContents(panel);
    }

    public OutputWindow(Rect source, OutputSelection selection)
    {
        anchor = source;
        this.selection = selection;
        doWindowBackground = drawShadow = preventCameraMotion = closeOnAccept = false;
        soundAppear = null;
        primary = selection.Actions.Where(a => a.Plan.Sites.Count == selection.Machines.Count).Take(2).ToList();
        extra = selection.Actions.Except(primary).ToList();
        withPorts = selection.Machines.Where(m => selection.Rings[m].Any(s => s.Kind == OutputKind.Port)).ToList();
        model = selection.Machines.MaxBy(m => m.OutputCells.Count).parent.def.uiIcon;
        Layout();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!selection.StillSelected || !WorldRendererUtility.DrawingMap) Close(false);
    }

    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        Layout();
    }

    public override void OnCancelKeyPressed()
    {
        Event.current.Use();
        Back();
    }

    private void Back()
    {
        if (Pinned) { decisions.Pop(); Layout(); }
        else if (page == Page.Ports) Go(Page.Manual, manualOffset);
        else if (page is Page.Sides or Page.Review or Page.Manual) Go(Page.More);
        else if (page == Page.More) Go(Page.Main);
        else Close();
    }

    private void Go(Page next, int start = 0)
    {
        page = next;
        offset = start;
        Layout();
    }

    private Rect Area(float height)
    {
        float x = Mathf.Clamp(anchor.center.x - 120, 5f, UI.screenWidth - Width - 5f);
        float y = Mathf.Clamp(anchor.y - height - 7, 5f, UI.screenHeight - height - 5f);
        return new Rect(Mathf.Round(x), Mathf.Round(y), Width, height);
    }

    private void Layout()
    {
        controls.Clear();
        tiles.Clear();
        showAllCaption = false;
        if (page is Page.Main or Page.Sides) LayoutDiagram();
        else LayoutList();
        windowRect = panel;
    }

    private void LayoutDiagram()
    {
        int width = 1, height = 1;
        foreach (var m in selection.Machines)
        {
            var r = m.parent.OccupiedRect();
            bool swap = Local && OutputSite.Turns(m) % 2 == 1;
            width = Math.Max(width, swap ? r.Height : r.Width);
            height = Math.Max(height, swap ? r.Width : r.Height);
        }
        panel = Area(234);
        float pitch = Math.Min(42f, 162f / (Math.Max(width, height) + 2));
        var mid = new Vector2(panel.x + 94, panel.y + 116);
        body = Centered(mid, width * pitch - 5, height * pitch - 5);
        for (int y = -1; y <= height; y++)
        for (int x = -1; x <= width; x++)
        {
            if (x >= 0 && x < width && y >= 0 && y < height) continue;
            var edge = OutputEdge.At(x, y, width, height);
            var center = mid + new Vector2(x - (width - 1) * .5f, y - (height - 1) * .5f) * pitch;
            tiles.Add(new Tile(Centered(center, pitch - 3), edge, selection.At(edge, Local)));
        }

        Rect Right(int y, int h) => new(panel.x + 184, panel.y + y, Width - 196, h);
        if (Pinned)
        {
            var d = decisions.Peek();
            heading = OutputText.Format("Choose", d.Count);
            AddAction(Right(42, 47), d.First, d.Edge);
            AddAction(Right(96, 47), d.Second, d.Edge);
            controls.Add(new(Right(149, 43), "‹  " + OutputText.Get("Back") + "  (Esc)", Back, Link: true));
        }
        else if (Local)
        {
            heading = OutputText.Get("Sides");
            OutputEdge[] edges = [new(0, -1), new(0, 1), new(-1, 0), new(1, 0)];
            string[] keys = ["Front", "Rear", "Left", "Right"];
            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i];
                var plan = selection.At(edge, true);
                controls.Add(new(Right(40 + i * 39, 35), OutputText.Get(keys[i]), () => Decide(plan, edge), plan));
            }
        }
        else
        {
            heading = OutputText.Get("Where");
            showAllCaption = primary.Count == 1;
            for (int i = 0; i < primary.Count; i++)
                AddAction(Right(showAllCaption ? 78 : 42 + i * 54, 47), primary[i]);
            controls.Add(new(Right(primary.Count == 0 ? 95 : 149, 43), OutputText.Get("More") + "  ›",
                () => Go(Page.More), Link: true));
        }
        if (!Pinned && Local) AddBack();
    }

    private void AddBack() =>
        controls.Add(new(new Rect(panel.x + 9, panel.y + 3, 82, 28), "‹  " + OutputText.Get("Back"), Back, Link: true));

    private void AddAction(Rect rect, OutputAction action, OutputEdge? edge = null)
    {
        void Select()
        {
            if (edge.HasValue) Decide(action.Plan, edge.Value);
            else if (action.Plan.Sites.Count == selection.Machines.Count) Apply(action.Plan);
            else { review = action.Plan; Go(Page.Review); }
        }
        controls.Add(new(rect, action.Label, Select, action.Plan, action.IconDef, action.Subtitle));
    }

    private void LayoutList()
    {
        var options = page == Page.Ports ? OutputSelection.Ports(selection.Rings[editing]) : [];
        int count = page switch
        {
            Page.More => extra.Count + (withPorts.Count > 0 ? 2 : 1),
            Page.Manual => withPorts.Count,
            Page.Ports => options.Length + 1,
            _ => selection.Machines.Count
        };
        int capacity = Mathf.Clamp((int)((Math.Max(235, anchor.y) - 144) / RowHeight), 2, 8);
        int shown = Math.Min(count - offset, capacity);
        bool pages = count > capacity;
        bool confirm = page is Page.Manual or Page.Review;
        panel = Area(46 + shown * RowHeight + (pages ? 34 : 0) + (confirm ? 45 : 0));
        heading = page switch
        {
            Page.More => OutputText.Get("Other"),
            Page.Manual => OutputText.Get("Manual"),
            Page.Ports => OutputText.Format("Machine", selection.Machines.IndexOf(editing) + 1),
            _ => OutputText.Get("Review")
        };
        AddBack();
        Rect Row(int i) => new(panel.x + Pad, panel.y + 40 + (i - offset) * RowHeight, Width - Pad * 2, 38);
        for (int i = offset; i < offset + shown; i++)
        {
            var r = Row(i);
            if (page == Page.More)
            {
                if (i < extra.Count)
                {
                    var action = extra[i];
                    if (action.Plan.Sites.Count < selection.Machines.Count)
                        action = action with { Subtitle = OutputText.Count(action.Plan.Sites.Count, selection.Machines.Count) };
                    AddAction(r, action);
                }
                else if (i == count - 1)
                    controls.Add(new(r, OutputText.Get("SidesLink") + "  ›", () => Go(Page.Sides)));
                else controls.Add(new(r, OutputText.Get("Manual") + "  ›", BeginManual));
            }
            else if (page == Page.Ports)
            {
                var site = i < options.Length ? options[i] : null;
                controls.Add(new(r, site?.Description ?? OutputText.Get("Skip"), () =>
                {
                    if (site == null) manual.Remove(editing);
                    else manual[editing] = site;
                    Go(Page.Manual, manualOffset);
                }, site == null ? null : OutputPlan.From([site]), Selected: manual.GetValueOrDefault(editing) == site));
            }
            else
            {
                var m = page == Page.Review ? selection.Machines[i] : withPorts[i];
                var target = page == Page.Review ? review.Sites.FirstOrDefault(s => s.Machine == m) : manual.GetValueOrDefault(m);
                string label = (selection.Machines.IndexOf(m) + 1) + "    " + (target?.Description ?? OutputText.Get("Skip"));
                if (page == Page.Review) controls.Add(new(r, label, null, Selected: target != null));
                else controls.Add(new(r, label + "   ›", () => { editing = m; manualOffset = offset; Go(Page.Ports); }));
            }
        }

        float y = Row(offset + shown).y;
        if (pages)
        {
            if (offset > 0) controls.Add(new(new Rect(panel.x + Pad, y, 74, 28), "‹", () => Go(page, offset - capacity)));
            controls.Add(new(new Rect(panel.center.x - 87, y, 174, 28), $"{offset + 1}–{offset + shown} / {count}", null, Link: true));
            if (offset + shown < count) controls.Add(new(new Rect(panel.xMax - 86, y, 74, 28), "›", () => Go(page, offset + capacity)));
            y += 34;
        }
        if (confirm)
        {
            var plan = page == Page.Review ? review : OutputPlan.From(manual.Values);
            var caption = "RFE_Output_Apply".Translate(plan.Sites.Count, selection.Machines.Count);
            controls.Add(new(new Rect(panel.x + Pad, y, Width - Pad * 2, 38), caption,
                plan.Sites.Count > 0 ? () => Apply(plan) : null, plan, Selected: plan.Sites.Count > 0));
        }
    }

    private void BeginManual()
    {
        manual.Clear();
        foreach (var m in withPorts)
        {
            var ports = OutputSelection.Ports(selection.Rings[m]);
            var target = ports.Length == 1 ? ports[0] : ports.FirstOrDefault(s => s.Current);
            if (target != null) manual.Add(m, target);
        }
        Go(Page.Manual);
    }

    // Keep the direction and all certain assignments pinned. A belt vs port
    // question can be answered for several machines in one click, regardless
    // of the side on which each machine's own port lies.
    private void Decide(OutputPlan plan, OutputEdge edge)
    {
        if (plan.Blocked) return;
        if (!plan.NeedsChoice) { Apply(plan); return; }
        var sample = plan.Choices[0];
        bool Together((OutputSite First, OutputSite Second) p) =>
            p.First.Kind == sample.First.Kind && p.Second.Kind == sample.Second.Kind &&
            (sample.First.Kind != sample.Second.Kind ||
             p.First.Receiver.Target == sample.First.Receiver.Target && p.Second.Receiver.Target == sample.Second.Receiver.Target);

        var batch = plan.Choices.Where(Together).ToList();
        OutputAction Option(bool second)
        {
            var selected = batch.Select(p => second ? p.Second : p.First).ToList();
            var result = OutputPlan.From(plan.Sites.Concat(selected));
            result.Choices.AddRange(plan.Choices.Where(p => !Together(p)));
            return OutputSelection.ActionFor(selected, result);
        }
        decisions.Push(new(plan, edge, batch.Count, Option(false), Option(true)));
        Layout();
    }

    private void Apply(OutputPlan plan)
    {
        if (!selection.Apply(plan))
        {
            Messages.Message(OutputText.Get("Changed"), MessageTypeDefOf.RejectInput, false);
            Close(false);
            return;
        }
        Close();
        if (plan.Sites.Count > 1)
        {
            var message = OutputText.Summary(plan.Sites, true);
            if (message.Length > 85) message = OutputText.Summary(plan.Sites, false);
            Messages.Message(message, MessageTypeDefOf.SilentInput, false);
        }
    }

    public override void DoWindowContents(Rect inRect)
    {
        var ev = Event.current;
        if (ev.type is not (EventType.MouseDown or EventType.Repaint)) return;
        Vector2 pointer = ev.mousePosition;
        var control = controls.Find(c => c.Rect.Contains(pointer));
        var tile = !Pinned && control == null ? tiles.Find(t => t.Rect.ExpandedBy(1.5f).Contains(pointer)) : null;
        var hit = !Pinned && !panel.Contains(pointer) && !anchor.Contains(pointer)
            ? selection.ByCell.GetValueOrDefault(UI.UIToMapPosition(pointer.x, UI.screenHeight - pointer.y).ToIntVec3()) : null;
        var site = hit?.Count == 1 ? hit[0] : null;
        OutputEdge? edge = Pinned ? decisions.Peek().Edge : tile?.Edge ?? site?.Edge(Local);
        var plan = control?.Preview ?? tile?.Plan;
        if (Pinned) plan ??= decisions.Peek().Source;
        else if (page == Page.Manual) plan = OutputPlan.From(manual.Values);
        else if (page == Page.Review) plan = review;
        else if (site != null && page != Page.Ports) plan = selection.At(site.Edge(Local), Local);

        if (ev.type == EventType.MouseDown && ev.button is 0 or 1)
        {
            bool cancel = ev.button == 1;
            ev.Use();
            if (cancel) Back();
            else if (anchor.Contains(pointer)) Close();
            else if (control != null) control.Run?.Invoke();
            else if (Pinned || page == Page.Review) return;
            else if (page is Page.Manual or Page.Ports)
            {
                var port = hit?.FirstOrDefault(s => s.Kind == OutputKind.Port && (page == Page.Manual || s.Machine == editing));
                if (port != null && hit.Count(s => s.Kind == OutputKind.Port && (page == Page.Manual || s.Machine == editing)) == 1)
                {
                    manual[port.Machine] = port;
                    Go(Page.Manual, page == Page.Ports ? manualOffset : offset);
                }
            }
            else if (edge.HasValue && plan != null) Decide(plan, edge.Value);
            else if (hit?.Count > 1) Messages.Message(OutputText.Get("Shared"), MessageTypeDefOf.RejectInput, false);
            else if (!panel.Contains(pointer)) Close();
            return;
        }
        if (ev.type != EventType.Repaint) return;
        var font = Text.Font;
        var align = Text.Anchor;
        var tint = GUI.color;
        bool wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            GUI.color = Color.white;
            DrawMap(plan, edge, site, hit?.Count > 1);
            DrawPanel(control, plan, edge, site, hit?.Count > 1);
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = align;
            Text.WordWrap = wrap;
            GUI.color = tint;
        }
    }
}
