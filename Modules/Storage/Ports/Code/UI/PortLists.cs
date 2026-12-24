using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Store = Verse.Thing;

namespace ProjectRimFactory.Storage.UI.Ports;

internal sealed partial class PortWindow
{

    private void Pages(float x, float y, int count, int size)
    {
        if (count <= size)
            return;
        if (offset > 0)
            ButtonAt("prev", new Rect(x, y, 35, 30), "<", () => offset -= size);
        Mid(new Rect(x + 36, y, 58, 30), (offset / size + 1) + "/" + ((count + size - 1) / size), Sub);
        if (offset + size < count)
            ButtonAt("next", new Rect(x + 95, y, 35, 30), ">", () => offset += size);
    }

    private List<Store> FilteredStores() => search.Length == 0 ? stores :
        stores.Where(s => Name(s).Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToList();

    private Rect StoreViewport => new(panel.x + 16, panel.y + 103, panel.width - 32,
        stores.Count <= 2 ? 116 : 238 - (FullPickerHeight - panel.height));

    private void StoreList(float x, float y, float w, Store hover)
    {
        bool many = stores.Count > 2;
        var list = FilteredStores();
        if (many)
        {
            var input = new Rect(x, y, w, 33);
            bool focused = activeField == Field.Search;
            Box(input, focused ? Mint : Line, Ink);
            if (focused)
                EditField(input);
            else
                LabelAt(input.ContractedBy(5), search.Length == 0 ? T("Search") : search, Sub);
            Hit("search", input, () => StartField(Field.Search, input, search));
        }
        else
            LabelAt(new Rect(x, y, w, 30), T("Map"), Sub);
        if (list.Count == 0)
            Mid(new Rect(x, y + 65, w, 55), T("NoneAvailable"), Sub);
        StoreRows(list, true, hover);
        float fy = panel.yMax - 57;
        string hint = hover == null ? T("Hint") : T("LinkEdit") + "  " + CountOf(Changes(hover));
        LabelAt(new Rect(x, fy - 58, w, 39), hint, hover == null ? Sub : Mint);
        Fill(new Rect(x, fy - 16, w, 1), Line);
        ButtonAt("back", new Rect(x, fy, 142, 40), T("Back"), BackToMain);
        ButtonAt("unlink", new Rect(x + w - 145, fy, 145, 40), T("Unlink"), () => Pick(null), false, 0xffb2a1);
    }

    // Render and route the same native scroll view on input events as well as
    // repaints. Row hits use the visible screen rectangle, clipped to the list.
    private void StoreRows(List<Store> list, bool draw, Store hover = null)
    {
        const float rowHeight = 55, pitch = 61;
        var viewport = StoreViewport;
        float height = Math.Max(viewport.height, list.Count * pitch - (pitch - rowHeight));
        float w = viewport.width - (height > viewport.height ? 20 : 0);
        if (!draw)
            foreach (var store in stores)
                hits.Remove("store" + store.thingIDNumber);

        Widgets.BeginScrollView(viewport, ref storeScroll, new Rect(0, 0, w, height));
        try
        {
            for (int i = (int)(storeScroll.y / pitch); i < list.Count; i++)
            {
                var s = list[i];
                var area = new Rect(0, i * pitch, w, rowHeight);
                float top = viewport.y + area.y - storeScroll.y;
                if (top >= viewport.yMax)
                    break;
                if (top + rowHeight <= viewport.y)
                    continue;

                float hitTop = Math.Max(top, viewport.y);
                float hitBottom = Math.Min(top + rowHeight, viewport.yMax);
                Hit("store" + s.thingIDNumber, new Rect(viewport.x, hitTop, w, hitBottom - hitTop), () => Pick(s));
                if (draw)
                    DrawStoreRow(area, s, hover == s);
            }
        }
        finally { Widgets.EndScrollView(); }
    }

    private static string Stage(Thing thing) => thing is Frame ? T("Building") : T("Planned");

    private void DrawStoreRow(Rect area, Store store, bool hot)
    {
        float x = area.x, w = area.width;
        int n = batch.Count(p => p.Target == store);
        int eligible = batch.Count(p => p.Accepts(store));
        Box(area, hot ? Mint : n == batch.Count ? Teal : Line, hot ? 0x2c493f : 0x283744, hot ? 2 : 1);
        Pic(new Rect(x + 9, area.y + 7, 41, 41), PortConstruction.Definition(store).uiIcon);
        bool planned = store is Blueprint_Build or Frame;
        float width = batch.Count == 1 ? w - (n == 0 ? 72 : 160) : 177;
        LabelAt(new Rect(x + 61, area.y, width, planned ? 29 : 55), Name(store), hot ? Mint : Paper);
        if (planned)
            LabelAt(new Rect(x + 61, area.y + 27, w - 70, 24),
                $"{Stage(store)}  ·  {store.Position.x}, {store.Position.z}", Gold);
        Right(new Rect(x + 241, area.y, w - 251, planned ? 29 : 55),
            batch.Count == 1 ? (n == 1 ? T("Current") : "") : eligible < batch.Count ? T("Compatible") + " " + CountOf(eligible) : T("Now") + " " + CountOf(n), eligible < batch.Count ? Gold : Sub);
    }

    private void Overview(float x, float y, float w)
    {
        bool? access = overview switch
        {
            Building_MassStorageUnitPowered unit => unit.PortPanelAccess,
            Building_ColdStoragePowered cold => cold.PortPanelAccess,
            _ => null
        };
        if (access.HasValue)
            CheckBox("access", new Rect(x, y + 3, 216, 39), T("Access"), access, () =>
            {
                if (overview is Building_MassStorageUnitPowered unit)
                    unit.PortPanelAccess = !access;
                if (overview is Building_ColdStoragePowered cold)
                    cold.PortPanelAccess = !access;
            });
        if (overview is Building_MassStorageUnit mass)
            ButtonAt("reorg", new Rect(x + w - 157, y + 5, 157, 35), T("Sort"), () =>
            {
                mass.RefreshStorage(true);
                Messages.Message("PRFReorganize_Message".Translate(), MessageTypeDefOf.NeutralEvent);
            });
        if (overview is Blueprint_Build or Frame)
            LabelAt(new Rect(x, y + 4, w, 40), T("PendingLinks"), Gold);
        Fill(new Rect(x, y + 56, w, 1), Line);
        LabelAt(new Rect(x, y + 65, w - 132, 33), T("Ports") + "  ·  " + batch.Count, Sub);
        Pages(x + w - 130, y + 65, batch.Count, 4);
        for (int i = offset; i < Math.Min(offset + 4, batch.Count); i++)
        {
            var p = batch[i];
            var r = new Rect(x, y + 104 + (i - offset) * 49, w, 43);
            Box(r, r.Contains(Cursor) ? Paper : Line, r.Contains(Cursor) ? 0x384a57 : 0x263642);
            var c = FlowColor(p.IOMode);
            Fill(new Rect(x, r.y, 4, r.height), c);
            bool planned = p.Owner is Blueprint_Build or Frame;
            PortNameAt(new Rect(x + 14, r.y, 190, planned ? 23 : r.height), p.RenamableLabel);
            if (planned) LabelAt(new Rect(x + 14, r.y + 21, 190, 21),
                $"{Stage(p.Owner)}  ·  {p.Owner.Position.x}, {p.Owner.Position.z}", Gold);
            Right(new Rect(x + 205, r.y, w - 246, r.height), p.Advanced ? T("OnDemand") : FlowName(p.IOMode), c);
            Chevron(new Vector2(r.xMax - 17, r.center.y), Sub);
            Hit("port" + p.Owner.thingIDNumber, r, () => Focus([p]));
        }
        if (batch.Count == 0)
            Mid(new Rect(x, y + 110, w, 48), T("Empty"), Sub);
        else
            ButtonAt("all", new Rect(x, panel.yMax - 60, w, 43), T("Choose"), () => Focus(batch), true);
    }
}
