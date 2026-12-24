using System.Collections.Generic;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers.Special;

internal sealed class QuantumSummary : Window
{
    internal static readonly Color Gold = new(1f, .84f, .52f);
    internal static readonly Color Blue = new(.61f, .86f, 1f);
    private const float RowHeight = 33f;
    private readonly Map map;
    private readonly QuantumProduction production;
    private readonly List<(ThingDef Def, string Label, QuantumCount Count)> rows = [];
    private bool lifetime;
    private Vector2 scroll;
    private long displayed = -1;

    internal static void Open(Map map)
    {
        if (map != null && !Find.WindowStack.IsOpen<QuantumSummary>())
            Find.WindowStack.Add(new QuantumSummary(map));
    }

    private QuantumSummary(Map map)
    {
        this.map = map;
        production = map.GetComponent<PRFMapComponent>().Quantum;
        lifetime = !production.Recent.Any;
        forcePause = false;
        closeOnClickedOutside = true;
        draggable = true;
        doCloseX = true;
    }

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 12f, 570f),
        Mathf.Min(UI.screenHeight - 12f, 228f + Mathf.Clamp(production.Products.Count, 3, 10) * RowHeight));

    public override void PostClose()
    {
        if (Find.Maps.Contains(map))
            production.MarkRead(System.Environment.TickCount64);
        base.PostClose();
    }

    private void Refresh()
    {
        var made = production.Total.Legendary + production.Total.Masterwork;
        if (displayed == made) return;
        displayed = made;
        rows.Clear();
        foreach (var (key, count) in production.Products)
        {
            if (!lifetime && !count.Recent.Any) continue;
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(key);
            rows.Add((def, def == null ? key : def.LabelCap.ToString(), count));
        }
        rows.Sort((a, b) => string.Compare(a.Label, b.Label, System.StringComparison.CurrentCultureIgnoreCase));
    }

    public override void DoWindowContents(Rect area)
    {
        if (Find.CurrentMap != map)
        {
            Close(false);
            return;
        }
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, area.width - 25, 37), "RFE.Quantum.Title".Translate());
        Text.Font = GameFont.Small;
        float half = (area.width - 4) / 2;
        if (Choice(new Rect(0, 39, half, 32), "RFE.Quantum.Recent", !lifetime) ||
            Choice(new Rect(half + 4, 39, half, 32), "RFE.Quantum.Lifetime", lifetime))
        {
            lifetime = !lifetime;
            displayed = -1;
            scroll = default;
        }

        Refresh();
        float width = area.width - 18;
        var body = new Rect(0, 110, area.width, area.height - 192);
        var total = lifetime ? production.Total : production.Recent;
        Text.Anchor = TextAnchor.MiddleLeft;
        Line(new Rect(0, 76, width, RowHeight), "RFE.Quantum.Item".Translate(),
            "RFE.Quantum.Legendary".Translate(), "RFE.Quantum.Masterwork".Translate());
        Widgets.DrawLightHighlight(new Rect(0, body.yMax + 2, area.width, RowHeight));
        Line(new Rect(0, body.yMax + 2, width, RowHeight), "RFE.Quantum.Total".Translate(),
            total.Legendary.ToString(), total.Masterwork.ToString());
        Text.Anchor = TextAnchor.UpperLeft;
        if (rows.Count == 0)
        {
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(body, (lifetime ? "RFE.Quantum.Empty" : "RFE.Quantum.NoNew").Translate());
            Text.Anchor = TextAnchor.UpperLeft;
        }
        else DrawProducts(body, width);

        var toggle = new Rect(0, area.height - 33, area.width - 130, 30);
        Widgets.CheckboxLabeled(toggle, "RFE.Quantum.Show".Translate(),
            ref Current.Game.GetComponent<PRFGameComponent>().ShowQuantumSummary);
        TooltipHandler.TipRegion(toggle, "RFE.Quantum.ShowTip".Translate());
        if (Widgets.ButtonText(new Rect(area.width - 110, area.height - 35, 110, 35), "Close".Translate()))
            Close();
    }

    private static bool Choice(Rect rect, string key, bool active)
    {
        if (!active) return Widgets.ButtonText(rect, key.Translate());
        Widgets.DrawHighlightSelected(rect);
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(rect, key.Translate());
        Text.Anchor = TextAnchor.UpperLeft;
        return false;
    }

    private void DrawProducts(Rect body, float width)
    {
        Widgets.BeginScrollView(body, ref scroll, new Rect(0, 0, width, RowHeight * rows.Count));
        for (int i = (int)(scroll.y / RowHeight); i < rows.Count && i * RowHeight < scroll.y + body.height; ++i)
        {
            var (def, label, count) = rows[i];
            var rect = new Rect(0, i * RowHeight, width, RowHeight);
            if (i % 2 == 0) Widgets.DrawLightHighlight(rect);
            Widgets.DrawHighlightIfMouseover(rect);
            var values = lifetime ? count.Total : count.Recent;
            if (def != null) Widgets.DefIcon(new Rect(4, rect.y + 2, 29, 29), def);
            Text.Anchor = TextAnchor.MiddleLeft;
            Line(rect, label, values.Legendary.ToString(), values.Masterwork.ToString(), 40);
            Text.Anchor = TextAnchor.UpperLeft;
        }
        Widgets.EndScrollView();
    }

    private static void Line(Rect rect, string label, string legendary, string masterwork, float pad = 6)
    {
        float col = Mathf.Min(130, rect.width * .29f);
        var name = new Rect(pad, rect.y, rect.width - 2 * col - pad, rect.height);
        Widgets.LabelEllipses(name, label);
        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(new Rect(rect.width - 2 * col, rect.y, col, rect.height), legendary.Colorize(Gold));
        Widgets.Label(new Rect(rect.width - col, rect.y, col, rect.height), masterwork.Colorize(Blue));
        Text.Anchor = TextAnchor.MiddleLeft;
    }
}
