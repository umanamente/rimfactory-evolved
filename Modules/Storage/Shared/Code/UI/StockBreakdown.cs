using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Storage.UI.StockDrawing;

namespace ProjectRimFactory.Storage.UI;

public partial class ITab_Items
{
    private sealed class Breakdown
    {
        internal readonly List<ThingDef> Materials = [];
        internal readonly List<int> Grades = [];
        internal readonly List<int> Sizes = [];
        internal readonly Dictionary<(ThingDef material, int grade), long> Cells = [];
        internal readonly Dictionary<int, int> Batches = [];
        internal readonly List<StockEntry> Rows = [];
        internal long Units, Available;
        internal bool Matrix => Grades.Count > 0 || Materials.Count > 0;
        internal void Clear()
        {
            Materials.Clear();
            Grades.Clear();
            Sizes.Clear();
            Cells.Clear();
            Batches.Clear();
            Rows.Clear();
        }
    }

    private readonly Breakdown breakdown = new();
    private ThingDef material;
    private int grade = -1, batch, access;
    private float rowOffset;
    private int dockRows;
    private const int MinimumRowHeight = 45;

    private void BuildBreakdown()
    {
        var b = breakdown;
        b.Clear();
        if (selected == null) return;
        foreach (var entry in selected.Entries)
        {
            if (entry.Material != null && !b.Materials.Contains(entry.Material)) b.Materials.Add(entry.Material);
            if (entry.Grade >= 0 && !b.Grades.Contains(entry.Grade)) b.Grades.Add(entry.Grade);
            b.Batches[entry.Amount] = b.Batches.GetValueOrDefault(entry.Amount) + 1;
            if (entry.Grade < 0 && entry.Material == null) continue;
            void Add(ThingDef mat, int q)
            {
                var key = (mat, q);
                b.Cells[key] = b.Cells.GetValueOrDefault(key) + entry.Amount;
            }
            Add(entry.Material, entry.Grade);
            if (entry.Grade >= 0) Add(entry.Material, -1);
            if (entry.Material != null) Add(null, entry.Grade);
        }
        b.Grades.Sort();
        b.Materials.Sort((a, c) => string.Compare(a.label, c.label, StringComparison.CurrentCultureIgnoreCase));
        b.Sizes.AddRange(b.Batches.Keys);
        b.Sizes.Sort((a, c) => c.CompareTo(a));
        if (details) FilterRows();
    }

    private int DockCount => breakdown.Matrix ? Math.Max(1, breakdown.Materials.Count) : breakdown.Sizes.Count;
    private bool HasTotals => breakdown.Matrix && breakdown.Materials.Count > 1;
    private int DockHeight(float available)
    {
        int fixedHeight = 49 + (breakdown.Matrix ? 26 : 0) + (HasTotals ? 26 : 0);
        dockRows = Math.Clamp((int)(available - fixedHeight - 135) / 26, 1, 3);
        materialPage = Math.Clamp(materialPage, 0, (DockCount - 1) / dockRows);
        return fixedHeight + Math.Min(dockRows, DockCount) * 26;
    }

    private void DrawDock(Rect r)
    {
        var kind = selected;
        if (Paint)
        {
            Widgets.DrawBoxSolid(r, Well);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 47), Slot);
        }
        bool narrow = r.width < 615;
        bool paged = DockCount > dockRows;
        float pagerWidth = paged ? narrow ? 90 : 118 : 0;
        float pagerX = r.xMax - 197 - pagerWidth;
        float labelX = narrow && paged ? r.x + 7 : r.x + 49;
        if (!narrow || !paged) Item(new Rect(r.x + 4, r.y + 4, 39, 39), kind.Entries[0].Stack);
        Left(new Rect(labelX, r.y, pagerX - labelX - 4, 25), kind.Name + " · " + "RFE_Stock_Units".Translate(kind.Units), Color.white, narrow ? GameFont.Tiny : GameFont.Small);
        var info = "RFE_Stock_Available".Translate(StockKind.Number(kind.Total - kind.Locked)).ToString();
        if (kind.Locked > 0) info += " · " + "RFE_Stock_Locked".Translate(StockKind.Number(kind.Locked));
        else info += " · " + T("Stacks") + " " + kind.Stacks;
        Left(new Rect(labelX, r.y + 23, pagerX - labelX - 4, 21), info, Soft, GameFont.Tiny);
        var summary = new Rect(labelX, r.y, pagerX - labelX - 4, 46);
        if (Mouse.IsOver(summary)) TooltipHandler.TipRegion(summary, kind.Tip);
        if (paged)
        {
            if (Button(new Rect(pagerX, r.y + 8, 26, 30), "<", enabled: materialPage > 0)) materialPage--;
            Label(new Rect(pagerX + 26, r.y + 8, pagerWidth - 55, 30), $"{materialPage + 1}/{(DockCount + dockRows - 1) / dockRows}", Soft);
            if (Button(new Rect(r.xMax - 225, r.y + 8, 26, 30), ">", enabled: (materialPage + 1) * dockRows < DockCount)) materialPage++;
        }
        if (StarButton(new Rect(r.xMax - 193, r.y + 8, 32, 31), kind.Pin >= 0, T(kind.Pin >= 0 ? "Unpin" : "Pin")))
        {
            if (!view.Pins.Remove(kind.Def.defName)) view.Pins.Add(kind.Def.defName);
            dirty = reveal = true;
        }
        if (Button(new Rect(r.xMax - 155, r.y + 8, 118, 31), T(breakdown.Matrix ? "Instances" : "AllStacks"), true))
            Inspect();
        if (Icon(new Rect(r.xMax - 33, r.y + 9, 28, 28), TexButton.CloseXSmall, T("Close")))
        {
            Select(null);
            return;
        }
        r.yMin += 47;
        int start = materialPage * dockRows, end = Math.Min(start + dockRows, DockCount);
        if (breakdown.Matrix) Matrix(r, start, end);
        else
        {
            for (int i = start; i < end; i++)
            {
                int amount = breakdown.Sizes[i], n = breakdown.Batches[amount];
                var label = T(kind.Def.stackLimit == 1 ? "Single" : amount >= kind.Def.stackLimit ? "Full" : "Partial");
                var row = new Rect(r.x, r.y + (i - start) * 26, r.width, 26);
                Widgets.DrawHighlightIfMouseover(row);
                Left(new Rect(row.x + 9, row.y, row.width - 244, 26), label, Soft, GameFont.Tiny);
                Label(new Rect(row.xMax - 235, row.y, 104, 26), $"{n} × {amount}", Soft);
                Label(new Rect(row.xMax - 131, row.y, 122, 26), "RFE_Stock_Units".Translate(StockKind.Number((long)n * amount)), Blue,
                    GameFont.Small, TextAnchor.MiddleRight);
                if (Widgets.ButtonInvisible(row)) Inspect(sizeFilter: amount);
            }
        }
    }

    private void Matrix(Rect r, int start, int end)
    {
        var b = breakdown;
        float titleWidth = r.width < 615 ? 118 : 150;
        float totalWidth = r.width < 615 ? 60 : 75;
        float w = (r.width - titleWidth - totalWidth) / Math.Max(b.Grades.Count, 1);
        Left(new Rect(r.x + 9, r.y, titleWidth - 10, 26), b.Materials.Count > 0 ? T("Material") : T("Quality"), Soft, GameFont.Tiny);
        Label(new Rect(r.xMax - totalWidth, r.y, totalWidth, 26), T("Total"), Blue);
        for (int j = 0; j < b.Grades.Count; j++)
        {
            var q = (QualityCategory)b.Grades[j];
            var rect = new Rect(r.x + titleWidth + j * w, r.y, w, 26);
            Label(rect, w < 94 ? q.GetLabelShort() : q.GetLabel().CapitalizeFirst(), Soft, fit: true);
            if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, q.GetLabel());
        }
        for (int i = start; i < end + (HasTotals ? 1 : 0); i++)
        {
            bool total = i == end;
            var mat = total || b.Materials.Count == 0 ? null : b.Materials[i];
            float y = r.y + 26 * (1 + i - start);
            if (total) Widgets.DrawBoxSolid(new Rect(r.x, y, r.width, 26), Slot);
            Widgets.DrawBoxSolid(new Rect(r.x, y, r.width, 1), Border);
            string name = total ? T("Total") : mat?.LabelCap.ToString() ?? selected.Name;
            if (mat != null && Paint) Widgets.DefIcon(new Rect(r.x + 4, y + 2, 22, 22), mat);
            var title = new Rect(r.x + (mat == null ? 8 : 31), y, titleWidth - (mat == null ? 10 : 33), 26);
            Left(title, name, Soft, GameFont.Tiny);
            if (Mouse.IsOver(title)) TooltipHandler.TipRegion(title, name);
            for (int j = 0; j <= b.Grades.Count; j++)
            {
                bool sum = j == b.Grades.Count;
                int q = sum ? -1 : b.Grades[j];
                long units = sum && mat == null ? selected.Total : b.Cells.GetValueOrDefault((mat, q));
                var cell = sum ? new Rect(r.xMax - totalWidth, y, totalWidth, 26) : new Rect(r.x + titleWidth + j * w, y, w, 26);
                if (units > 0 && !(total && sum)) Widgets.DrawHighlightIfMouseover(cell);
                Label(cell, units == 0 ? "—" : StockKind.Number(units), units == 0 ? Color.gray : total || sum ? Blue : Color.white, GameFont.Small);
                if (units == 0 || total && sum) continue;
                if (Mouse.IsOver(cell)) TooltipHandler.TipRegion(cell, name + " · " + (sum ? T("AnyQuality") : ((QualityCategory)q).GetLabel()) + "\n" + T("Details"));
                if (Widgets.ButtonInvisible(cell)) Inspect(mat, q);
            }
        }
    }

    private void Inspect(ThingDef stuff = null, int quality = -1, int sizeFilter = 0)
    {
        material = stuff;
        grade = quality;
        batch = sizeFilter;
        access = 0;
        details = true;
        rowOffset = 0;
        FilterRows();
    }

    private void FilterRows()
    {
        var b = breakdown;
        b.Rows.Clear();
        b.Units = b.Available = 0;
        foreach (var e in selected.Entries)
        {
            if (material != null && material != e.Material || grade >= 0 && grade != e.Grade ||
                batch != 0 && batch != e.Amount || access == 1 && e.Locked || access == 2 && !e.Locked) continue;
            b.Rows.Add(e);
            b.Units += e.Amount;
            if (!e.Locked) b.Available += e.Amount;
        }
    }

    private void FilterOptions<TValue>(Rect rect, IEnumerable<TValue> values, TValue current,
        Func<TValue, string> name, Action<TValue> pick)
    {
        if (!Button(rect, name(current) + "  ▾", tip: name(current))) return;
        List<FloatMenuOption> options = [];
        foreach (var option in values)
            options.Add(new FloatMenuOption(name(option), () => { pick(option); rowOffset = 0; FilterRows(); }));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void DrawEntries(Rect area)
    {
        var b = breakdown;
        var kind = selected;
        bool narrow = area.width < 615;
        float back = narrow ? 82 : 120;
        float right = narrow ? 122 : 180;
        if (Button(new Rect(area.x, area.y, back, 33), "<  " + T("Back")))
        {
            details = false;
            return;
        }
        Item(new Rect(area.x + back + 5, area.y, 34, 34), kind.Entries[0].Stack);
        Left(new Rect(area.x + back + 43, area.y, area.width - back - right - 44, 33), kind.Name + " · " + "RFE_Stock_Units".Translate(StockKind.Number(b.Units) + " / " + kind.Units), Color.white, narrow ? GameFont.Tiny : GameFont.Small);
        Label(new Rect(area.xMax - right, area.y, right, 33), "RFE_Stock_Available".Translate(StockKind.Number(b.Available)), Soft, GameFont.Tiny, TextAnchor.MiddleRight);
        int filters = (b.Materials.Count > 0 ? 1 : 0) + (b.Grades.Count > 0 ? 1 : 0) + (b.Matrix ? 0 : 1) + 1;
        float w = (area.width + 6) / filters;
        Rect filter = new(area.x, area.y + 39, w - 6, 30);
        if (b.Materials.Count > 0)
        {
            FilterOptions(filter, b.Materials.Prepend(null), material, m => m?.LabelCap.ToString() ?? T("AnyMaterial"), m => material = m);
            filter.x += w;
        }
        if (b.Grades.Count > 0)
        {
            FilterOptions(filter, b.Grades.Prepend(-1), grade, q => q < 0 ? T("AnyQuality") : ((QualityCategory)q).GetLabel(), q => grade = q);
            filter.x += w;
        }
        if (!b.Matrix)
        {
            FilterOptions(filter, b.Sizes.Prepend(0), batch, n => n == 0 ? T("AnySize") : "RFE_Stock_Units".Translate(n).ToString(), n => batch = n);
            filter.x += w;
        }
        FilterOptions(filter, Enumerable.Range(0, 3), access, n => T(n == 0 ? "All" : n == 1 ? "Allowed" : "Forbidden"), n => access = n);
        area.yMin += 76;
        if (b.Rows.Count == 0)
        {
            if (Button(new Rect(area.center.x - 100, area.y + 12, 200, 32), T("Reset"))) Inspect();
            return;
        }
        Rect footer = new(area.x, area.yMax - 30, area.width, 30);
        area.yMax -= 35;
        int fullRows = Math.Max(1, (int)area.height / MinimumRowHeight);
        int pitch = Math.Max(MinimumRowHeight, (int)area.height / fullRows);
        area.height = fullRows * pitch;
        var grid = new StockLayout(b.Rows.Count, 1, pitch, (int)area.height, 0);
        rowOffset = BeginRows(area, grid, rowOffset, 3);
        try
        {
            int end = grid.After(rowOffset);
            for (int i = grid.First(rowOffset); i < end; i++)
                DrawEntry(new Rect(0, i * pitch, area.width - 18, pitch - 2), b.Rows[i], i);
        }
        finally { Widgets.EndScrollView(); }
        PageControls(footer, grid, ref rowOffset, b.Rows.Count, kind);
    }
}
