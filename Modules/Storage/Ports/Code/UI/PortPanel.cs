using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Port = ProjectRimFactory.Storage.UI.Ports.PortEndpoint;
using Store = Verse.Thing;
using Mode = ProjectRimFactory.Storage.StorageIOMode;

namespace ProjectRimFactory.Storage.UI.Ports;

internal sealed partial class PortWindow
{
    public override void DoWindowContents(Rect bounds)
    {
        var align = Text.Anchor;
        var font = Text.Font;
        var wrap = Text.WordWrap;
        var tint = GUI.color;
        try
        {
            Text.WordWrap = false;
            GUI.color = Color.white;
            var count = batch.Count;
            bool single = count == 1;
            int outputs = batch.Count(p => p.IOMode == Mode.Output);
            var showing = page;
            float x = panel.x, y = panel.y, w = panel.width, h = panel.height;
            var hover = MapTarget();
            Port focus = null;
            if (page == Page.Storage)
            {
                foreach (var s in stores)
                    if (hits.TryGetValue("store" + s.thingIDNumber, out var row) && row.area.Contains(Cursor))
                        hover = s;
            }
            if (page == Page.Overview)
            {
                foreach (var p in batch)
                    if (hits.TryGetValue("port" + p.Owner.thingIDNumber, out var row) && row.area.Contains(Cursor))
                        focus = p;
            }
            MapOverlay(hover, focus);
            hits.Clear();
            Fill(new Rect(x + 5, y + 6, w, h), 0x050a0d, .45f);
            Box(panel, 0x758d9a, Bg, 1.5f);
            Fill(new Rect(x + 2, y + 2, w - 4, 51), 0x24333e);
            var label = showing == Page.Overview ? Name(overview) : showing == Page.Storage ? T("Picker") : single ? batch[0].RenamableLabel : T("Ports") + " × " + count;
            var icon = showing == Page.Overview || showing == Page.Storage ? StoreIcon : PortIcon;
            Pic(new Rect(x + 14, y + 9, 36, 36), icon);
            bool site = showing == Page.Overview && overview is not ILinkableStorageParent ||
                        showing == Page.Main && single && batch[0].Owner is not Building_StorageUnitIOBase;
            float titleWidth = site ? 203 : showing == Page.Main && single || showing == Page.Overview ? 158 : 236;
            Text.Font = GameFont.Medium;
            var title = new Rect(x + 60, y + 6, titleWidth, 42);
            var titleFont = Text.CalcSize(label).x > titleWidth ? GameFont.Small : GameFont.Medium;
            if (showing == Page.Main && single)
                PortNameAt(title, label, font: titleFont);
            else
                LabelAt(title, label, font: titleFont);
            if (showing == Page.Storage && !single)
                Right(new Rect(x + 235, y + 7, 122, 39), T("Count") + " × " + count);
            else if (single && showing == Page.Main && batch[0].Owner is Building_StorageUnitIOBase ||
                     showing == Page.Overview && overview is ILinkableStorageParent)
                ButtonAt("rename", new Rect(x + 225, y + 11, 133, 32), T("Edit"), Rename, false, Sub);
            else if (site)
                Right(new Rect(x + 265, y + 9, 93, 36), Stage(overview ?? batch[0].Owner), Gold);
            var close = new Rect(x + w - 48, y + 7, 39, 39);
            var m = close.center;
            Stroke(m - new Vector2(6, 6), m + new Vector2(6, 6), Sub);
            Stroke(m - new Vector2(-6, 6), m + new Vector2(-6, 6), Sub);
            Hit("close", close, () => Close());
            if (showing == Page.Main)
                MainPanel(x + 16, y + 66, w - 32, count, outputs, hover);
            if (showing == Page.Storage)
                StoreList(x + 16, y + 61, w - 32, hover);
            if (showing == Page.Overview)
                Overview(x + 16, y + 61, w - 32);
            if (highlightCommand)
                Outline(anchor, Teal, 2);
        }
        finally { Text.Font = font; Text.Anchor = align; Text.WordWrap = wrap; GUI.color = tint; }
    }

    private void MainPanel(float x, float y, float w, int count, int outputs, Store hover)
    {
        bool group = count > 1;
        bool all = outputs == 0 || outputs == count;
        var links = batch.Select(p => p.Target).Distinct().ToList();
        var common = links.Count == 1 ? links[0] : null;
        bool preview = hover != null && hover != common;
        string text = preview ? Name(hover) : links.Count > 1 ? T("Shared") : Name(common);
        var rr = new Rect(x + 88, y - 2, w - 88, 43);
        LabelAt(new Rect(x, y - 2, 85, 43), T("Store"), Paper);
        Box(rr, preview ? Mint : rr.Contains(Cursor) ? Paper : Line, preview ? 0x29483e : 0x283945, preview ? 2 : 1);
        Text.Font = GameFont.Small;
        bool showIcon = Text.CalcSize(text).x <= 204;
        if (showIcon) Pic(new Rect(rr.x + 9, rr.y + 5, 32, 32), StoreIcon);
        LabelAt(new Rect(rr.x + (showIcon ? 55 : 10), rr.y, showIcon ? 204 : 249, 43), text, preview ? Mint : Paper);
        Chevron(new Vector2(rr.xMax - 21, rr.center.y), Sub, true);
        Hit("stores", rr, () => { LoadStores(); page = Page.Storage; Layout(); });
        int eligible = hover == null ? count : batch.Count(p => p.Accepts(hover));
        bool far = !preview && batch.Any(p => p.Owner is Building_StorageUnitIOBase { Asleep: true });
        var hint = eligible < count ? T("Compatible") + "  " + CountOf(eligible) : preview ? T("Preview") + "   ·   " + T("MapOver") :
          common is Blueprint_Build or Frame ? T("Waiting") :
          far ? T("FarShort") : stores.Count == 0 ? T("NoneAvailable") : T("Direct");
        var marker = new Vector2(x + 10, y + 60);
        int tint = preview ? Mint : far ? Gold : Teal;
        Outline(new Rect(marker.x - 5, marker.y - 5, 10, 10), tint, 1.5f);
        for (int j = -1; j <= 1; j += 2)
        {
            Fill(new Rect(marker.x + j * 7 - 2, marker.y - 1, 4, 2), tint);
            Fill(new Rect(marker.x - 1, marker.y + j * 7 - 2, 2, 4), tint);
        }
        PortNameAt(new Rect(x + 30, y + 45, w - 30, 28), hint, tint);
        y += 88;
        float half = (w - 8) / 2;
        int flexible = batch.Count(p => p.CanChangeDirection);
        if (flexible > 0)
        {
            LabelAt(new Rect(x, y - 6, w, 24), T("Flow"), Sub);
            if (group)
                Right(new Rect(x, y - 6, w, 24), flexible == count ? T("EditAll") : T("Editable") + "  " + CountOf(flexible));
            for (int i = 0; i < 2; i++)
            {
                var opt = i == 0 ? Mode.Input : Mode.Output;
                var r = new Rect(x + i * (half + 8), y + 25, half, 43);
                int n = opt == Mode.Output ? outputs : count - outputs;
                bool active = n == count;
                int c = FlowColor(opt);
                Box(r, r.Contains(Cursor) ? Paper : active ? c : Line, active ? (i == 0 ? 0x244752 : 0x493d28) : 0x283640, active ? 2 : 1);
                var left = new Vector2(r.x + 12, r.center.y);
                var right = left + new Vector2(19, 0);
                if (i == 0)
                    Arrow(right, left, c);
                else
                    Arrow(left, right, c);
                var title = FlowName(opt);
                if (!all)
                    title += "  ·  " + n;
                LabelAt(new Rect(r.x + 43, r.y, r.width - 48, r.height), title, active || !all ? c : Paper);
                if (active)
                {
                    var a = new Vector2(r.xMax - 21, r.center.y);
                    Stroke(a - new Vector2(6, 0), a + new Vector2(-1, 5), c, 2.5f);
                    Stroke(a + new Vector2(-1, 5), a + new Vector2(7, -5), c, 2.5f);
                }
                Hit("mode" + i, r, () => { ChangePorts(new PortEdit { Direction = opt }); Layout(); });
            }
        }
        else
        {
            LabelAt(new Rect(x, y - 6, w, 24), batch.All(p => p.Advanced) ? T("Smart") : T("Fixed"), Gold);
            y -= 55;
        }
        y -= 57;
        var ready = batch.Where(Editable).ToList();
        if (ready.Count > 0)
        {
            var fold = new Rect(x, y + 138, w, 38);
            Fill(fold, fold.Contains(Cursor) ? 0x344652 : 0x24313c);
            LabelAt(new Rect(x + 10, fold.y, 207, 38), T("Limit"));
            if (group)
                Right(new Rect(x + 199, fold.y, w - 237, 38), CountOf(ready.Count), Gold);
            Chevron(new Vector2(fold.xMax - 17, fold.center.y), Sub, expanded);
            Hit("expand", fold, () => { expanded = !expanded; Layout(); });
            if (expanded)
                OutputControls(x, y + 184, w, half, ready);
        }
        float fy = panel.yMax - 56;
        Fill(new Rect(x, fy - 9, w, 1), Line);
        if (ready.Count > 0)
            ButtonAt("filter", new Rect(x, fy, w - 152, 40), T("Filter"), () => ChooseFilter(ready));
        ButtonAt("finish", new Rect(x + w - 142, fy, 142, 40), T("Close"), () => Close());
    }

    private void CheckBox(string id, Rect rect, string title, bool? state, Action action)
    {
        var mark = new Rect(rect.x + 2, rect.center.y - 10, 20, 20);
        Box(mark, rect.Contains(Cursor) ? Paper : Sub, Ink);
        if (state == null)
            Fill(new Rect(mark.x + 4, mark.y + 8, 12, 4), Mint);
        else if (state.Value)
            Fill(mark.ContractedBy(4), Mint);
        LabelAt(new Rect(rect.x + 29, rect.y, rect.width - 29, rect.height), title);
        Hit(id, rect, action);
    }

    private void OutputControls(float x, float y, float width, float half, List<Port> ports)
    {
        var values = ports.Select(p => p.Options).ToList();
        bool? State(Func<PortOptions, bool> read) => values.All(read) ? true : values.Any(read) ? null : false;
        for (int i = 0; i < 2; i++)
        {
            bool low = i == 0;
            var input = low ? Field.Minimum : Field.Maximum;
            string id = low ? "min" : "max";
            bool? enabled = State(v => low ? v.UseMin : v.UseMax);
            int? number = values.Select(v => low ? v.Min : v.Max).Distinct().Count() == 1 ? (low ? values[0].Min : values[0].Max) : null;
            float a = x + i * (half + 8);
            CheckBox(id + "On", new Rect(a, y, 105, 35), T(low ? "Low" : "High"), enabled, () =>
                ChangePorts(low ? new PortEdit { UseMin = enabled != true } : new PortEdit { UseMax = enabled != true }));
            var r = new Rect(a + 106, y, half - 106, 35);
            bool focused = activeField == input;
            int focusColor = invalidNumber ? 0xffb2a1 : Mint;
            Box(r, focused ? focusColor : r.Contains(Cursor) ? Paper : Line, Ink);
            if (focused)
            {
                EditField(r);
                if (invalidNumber)
                    TooltipHandler.TipRegion(r, T("InvalidLimit"));
            }
            else
            {
                string value = enabled == false ? "—" : enabled == null ? T("Varies") : number?.ToString() ?? T("Varies");
                Mid(r, value, enabled == true ? Paper : Sub);
            }
            Hit(id, r, () => StartField(input, r, number?.ToString() ?? ""));
        }
        bool? ban = State(v => v.Forbid);
        CheckBox("forbid", new Rect(x, y + 44, width, 28), T("Forbid"), ban, () => ChangePorts(new PortEdit { Forbid = ban != true }));
    }
}
