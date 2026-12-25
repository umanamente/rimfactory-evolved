using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage.Editables;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Storage.UI.StockDrawing;

namespace ProjectRimFactory.Storage.UI;

public partial class ITab_Items : ITab
{
    private ILinkableStorageParent storage;
    private StockView view;
    private StockIndex index;
    private StockKind selected;
    private readonly Dictionary<string, string> translations = [];
    private readonly string[] tabs = new string[7];
    private readonly StockOrder[] orders = Enum.GetValues<StockOrder>();
    private StockLocation searchLocation;
    private StockSection searchSection;
    private string query = "";
    private bool searching, favorites, fuzzy, dirty, changed, reveal, details;
    private int limit, materialPage;
    private string capacity, kinds;
    private ref StockLocation Location => ref (searching ? ref searchLocation : ref view.Tabs[(int)view.Section]);
    private StockSection Section => searching ? searchSection : view.Section;
    private bool Favorites => searching ? favorites : view.Favorites;

    public ITab_Items() => labelKey = "PRFItemsTab";

    private ILinkableStorageParent Target => SelThing is Building_StorageUnitIOBase port
        ? port.ReachableStorage : SelThing as ILinkableStorageParent;

    public override bool IsVisible => SelThing is Building_StorageUnitIOBase
        ? Target?.CanReceiveIO == true : Target != null;

    protected override void UpdateSize()
    {
        size = new Vector2(StockLayout.Width(ProjectRimFactory_ModSettings.StockTabWidth, Verse.UI.screenWidth), Mathf.Min(640, PaneTopY - 38));
    }

    public override void OnOpen()
    {
        base.OnOpen();
        changed = true;
        translations.Clear();
    }

    public override void Notify_ClearingAllMapsMemory()
    {
        base.Notify_ClearingAllMapsMemory();
        storage = null;
        view = null;
        index = null;
        selected = null;
        undo = null;
        breakdown.Clear();
        translations.Clear();
    }

    private string T(string key)
    {
        if (!translations.TryGetValue(key, out var value))
            translations[key] = value = ("RFE_Stock_" + key).Translate().ToString();
        return value;
    }

    private void Bind(ILinkableStorageParent target)
    {
        storage = target;
        var building = (Thing)target;
        view = Current.Game.GetComponent<StockPreferences>().For(building);
        limit = building.def.GetModExtension<DefModExtension_Crate>()?.limit ?? 0;
        index = new StockIndex();
        query = "";
        selected = null;
        undo = null;
        searching = details = false;
        materialPage = 0;
        changed = true;
    }

    private void UpdateList()
    {
        if (index.Refresh(storage.StoredItems, changed))
        {
            changed = false;
            dirty = true;
            capacity = StockKind.Number(index.Stacks) + (limit > 0 ? " / " + StockKind.Number(limit) : "");
            kinds = T("Kinds") + " " + index.All.Count;
        }
        if (!dirty && fuzzy == ProjectRimFactory_ModSettings.PRF_UseFuzzySearch) return;
        fuzzy = ProjectRimFactory_ModSettings.PRF_UseFuzzySearch;
        dirty = false;
        index.Filter(Section, Location.Family, query, Favorites, view.Pins, view.Order);
        if (Location.Family != null && !index.Families.ContainsKey(Location.Family))
        {
            Location.Family = null;
            index.Filter(Section, null, query, Favorites, view.Pins, view.Order);
        }
        for (int n = 0; n < tabs.Length; n++)
            tabs[n] = T(((StockSection)n).ToString()) + " " + index.Counts[n];
        var def = Location.Selection;
        selected = def == null ? null : index.Visible.Find(k => k.Def == def);
        if (selected == null)
        {
            details = false;
            Location.Selection = null;
        }
        BuildBreakdown();
    }

    protected override void FillTab()
    {
        if (Target is not { } target) return;
        if (target != storage) Bind(target);
        UpdateList();
        var color = GUI.color;
        var font = Text.Font;
        var anchor = Text.Anchor;
        var wrap = Text.WordWrap;
        try
        {
            Text.WordWrap = false;
            GUI.color = Color.white;
            var area = new Rect(10, 5, size.x - 20, size.y - 13);
            ResizeEdge();
            Header(area);
            if (undo != null && !undo.Valid(storage)) undo = null;
            if (undo != null)
            {
                DrawUndo(new Rect(area.x, area.yMax - 29, area.width, 29));
                area.yMax -= 32;
            }
            area.yMin += 39;
            if (details) DrawEntries(area);
            else
            {
                Toolbar(area);
                if (dirty) UpdateList();
                area.yMin += area.width < 615 ? 96 : 75;
                if (selected != null)
                {
                    var height = DockHeight(area.height);
                    DrawDock(new Rect(area.x, area.yMax - height, area.width, height));
                    area.yMax -= height + 5;
                }
                DrawGrid(area);
            }
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = anchor;
            Text.WordWrap = wrap;
            GUI.color = color;
        }
    }

    private int resizeControl;
    private float edgeOffset;

    private static void SaveWidth()
    {
        LoadedModManager.GetMod<ProjectRimFactory_ModComponent>().Settings.Write();
    }

    private void ResizeEdge()
    {
        var edge = new Rect(size.x - 10, 34, 10, size.y - 36);
        var ev = Event.current;
        bool over = Mouse.IsOver(edge);
        if (over) TooltipHandler.TipRegion(edge, T("Resize"));
        if (ev.type == EventType.MouseDown && ev.button == 0 && over)
        {
            if (ev.clickCount == 2)
            {
                ProjectRimFactory_ModSettings.StockTabWidth = StockLayout.DefaultWidth;
                SaveWidth();
            }
            else
            {
                resizeControl = GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
                edgeOffset = size.x - ev.mousePosition.x;
            }
            ev.Use();
        }
        if (resizeControl != 0)
        {
            bool released = ev.rawType == EventType.MouseUp;
            if (ev.rawType == EventType.MouseDrag || released)
            {
                int width = Mathf.RoundToInt(ev.mousePosition.x + edgeOffset);
                ProjectRimFactory_ModSettings.StockTabWidth = StockLayout.Width(width, Verse.UI.screenWidth);
                ev.Use();
            }
            if (released || (Paint && !Input.GetMouseButton(0)))
            {
                if (GUIUtility.hotControl == resizeControl) GUIUtility.hotControl = 0;
                resizeControl = 0;
                SaveWidth();
            }
        }
        if (!Paint) return;
        bool active = over || resizeControl != 0;
        if (active) Widgets.DrawBoxSolid(new Rect(edge.x + 3, edge.y, 4, edge.height), Selected);
        for (int i = -1; i <= 1; i++)
            Widgets.DrawBoxSolid(new Rect(edge.x + 3, edge.center.y + 7 * i - 2, 4, 4), active ? Blue : Soft);
    }

    private void Header(Rect r)
    {
        bool narrow = r.width < 615;
        float x = r.xMax - (narrow ? 209 : 236);
        float title = narrow ? 134 : 225;
        Left(new Rect(r.x + 3, r.y, title, 32), labelKey.Translate(), Color.white, GameFont.Medium);
        Left(new Rect(r.x + title + 6, r.y, x - r.x - title - 9, 32), kinds, Soft, narrow ? GameFont.Tiny : GameFont.Small);
        Layers(x, r.y + 12);
        Left(new Rect(x + 18, r.y, narrow ? 55 : 82, 27), T("Stacks"), Blue, narrow ? GameFont.Tiny : GameFont.Small);
        Label(new Rect(r.xMax - 137, r.y, 110, 27), capacity, Color.white, GameFont.Small, TextAnchor.MiddleRight);
        if (limit > 0 && Paint)
        {
            Widgets.DrawBoxSolid(new Rect(x, r.y + 28, r.xMax - x - 27, 3), Well);
            Widgets.DrawBoxSolid(new Rect(x, r.y + 28, (r.xMax - x - 27) * Mathf.Clamp01((float)index.Stacks / limit), 3), Blue);
        }
    }

    private void Toolbar(Rect r)
    {
        bool narrow = r.width < 615;
        float familyWidth = narrow ? 34 : 164;
        var field = new Rect(r.x, r.y, r.width - 240 - familyWidth, 32);
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.MiddleLeft;
        var textArea = field;
        if (query.Length > 0) textArea.width -= 30;
        // Keep keyboard focus when the clear button appears beside the field.
        GUI.SetNextControlName("RFE_Stock_Search");
        var input = Widgets.TextField(textArea, query, 80);
        if (query.Length == 0)
        {
            GUI.color = Soft;
            GUI.DrawTexture(new Rect(field.x + 7, field.y + 8, 16, 16), TexButton.Search);
            GUI.color = Color.white;
            Left(new Rect(field.x + 28, field.y, field.width - 30, 32), T("Search"), Soft);
        }
        else if (Icon(new Rect(field.xMax - 27, field.y + 3, 26, 26), TexButton.CloseXSmall, T("ClearSearch"))) input = "";
        if (input != query) Search(input);
        float x = field.xMax + 6;
        string family = Location.Family?.LabelCap.ToString() ?? T("Families");
        var filter = new Rect(x, r.y, familyWidth, 32);
        if (Button(filter, narrow ? "" : family + "  ▾", Location.Family != null, tip: family)) FamilyMenu();
        if (narrow && Paint)
        {
            for (int i = 0; i < 3; i++)
                Widgets.DrawBoxSolid(new Rect(x + 7 + i * 3, r.y + 9 + i * 6, 20 - 6 * i, 2), Soft);
        }
        x += familyWidth + 6;
        var order = view.Order == StockOrder.Stacks ? "StackOrder" : view.Order.ToString();
        if (Button(new Rect(x, r.y, 147, 32), T(order) + "  ▾"))
        {
            List<FloatMenuOption> choices = [];
            foreach (var sort in orders)
                choices.Add(new FloatMenuOption(T(sort == StockOrder.Stacks ? "StackOrder" : sort.ToString()), () =>
                {
                    view.Order = sort;
                    Location.Offset = 0;
                    dirty = true;
                }));
            Find.WindowStack.Add(new FloatMenu(choices));
        }
        if (StarButton(new Rect(x + 153, r.y, 34, 32), Favorites, T("Favorites")))
        {
            if (searching) favorites = !favorites;
            else view.Favorites = !view.Favorites;
            SwitchSection(StockSection.All);
            Location = default;
        }
        Rect density = new(x + 193, r.y, 35, 32);
        if (Button(density, "", view.Compact, tip: T(view.Compact ? "Normal" : "Compact")))
        {
            view.Compact = !view.Compact;
            reveal = selected != null;
        }
        if (Paint)
        {
            int n = view.Compact ? 2 : 3;
            for (int a = 0; a < n; a++)
                for (int b = 0; b < n; b++)
                    Widgets.DrawBoxSolid(new Rect(density.x + 9 + a * 18 / n, density.y + 8 + b * 18 / n, 18 / n - 2, 18 / n - 2), Soft);
        }
        float start = r.x;
        for (int i = 0; i < tabs.Length; i++)
        {
            float width = (r.width - 12) * (i switch { 0 or 2 => .105f, 1 or 4 => .16f, 5 => .195f, _ => .1375f });
            if (narrow)
            {
                if (i == 4) start = r.x;
                width = i < 4 ? (r.width - 6) / 4 : (r.width - 4) / 3;
            }
            var rect = new Rect(start, r.y + (narrow && i >= 4 ? 65 : 38), width, narrow ? 25 : 31);
            bool current = (int)Section == i;
            if (Button(rect, tabs[i], current, i == 0 || index.Counts[i] != 0, tabs[i])) SwitchSection((StockSection)i);
            if (current) Widgets.DrawBoxSolid(new Rect(start, rect.yMax - 2, width, 2), Blue);
            start += width + 2;
        }
    }

    private void Search(string text)
    {
        query = text;
        searching = text.Length != 0;
        searchSection = StockSection.All;
        searchLocation = default;
        favorites = false;
        materialPage = 0;
        dirty = true;
    }

    private void SwitchSection(StockSection section)
    {
        if (searching) { searchSection = section; searchLocation = default; }
        else view.Section = section;
        materialPage = 0;
        dirty = true;
    }

    private void FamilyMenu()
    {
        void Pick(ThingCategoryDef family)
        {
            Location = new StockLocation { Family = family };
            dirty = true;
        }
        var options = new List<FloatMenuOption> { new(T("Families"), () => Pick(null)) };
        foreach (var pair in index.Families.OrderBy(p => p.Key.label))
            options.Add(new FloatMenuOption(pair.Key.LabelCap + " (" + pair.Value + ")", () => Pick(pair.Key)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    // Move by complete rows on a wheel notch. Keep fractional input from a touchpad
    // and let the game's native scroll view handle the scrollbar and touch dragging.
    private static float BeginRows(Rect area, StockLayout grid, float offset, int rowsPerNotch)
    {
        var input = Event.current;
        if (input.type == EventType.ScrollWheel && Mouse.IsOver(area))
        {
            offset += input.delta.y / Event.scrollWheelDeltaPerTick * grid.Pitch * rowsPerNotch;
            input.Use();
        }
        var scroll = new Vector2(0, grid.Clamp(offset));
        Widgets.BeginScrollView(area, ref scroll, new Rect(0, 0, area.width - 18, grid.Height));
        return grid.Clamp(scroll.y);
    }

    private void DrawGrid(Rect r)
    {
        var items = index.Visible;
        if (items.Count == 0)
        {
            Label(new Rect(r.x, r.y + 8, r.width, 34), index.Stacks == 0 ? "PRFItemsTabLabel_Empty".Translate().ToString() : T("Empty"), Soft, GameFont.Small);
            if (Button(new Rect(r.center.x - 92, r.y + 48, 184, 32), T("Reset")))
            {
                Search("");
                view.Favorites = false;
                SwitchSection(StockSection.All);
                Location = default;
            }
            return;
        }

        var footer = new Rect(r.x, r.yMax - 30, r.width, 30);
        r.yMax -= 35;
        int gap = view.Compact ? 4 : 5;
        int columns = StockLayout.ColumnsFor((int)r.width, view.Compact);
        int visibleRows = Math.Max(1, (int)(r.height + gap) / (view.Compact ? 65 : 90));
        int pitch = Math.Max(1, (int)(r.height + gap) / visibleRows);
        r.height = visibleRows * pitch - gap;
        float cellWidth = (r.width - 18 + gap) / columns;
        var grid = new StockLayout(items.Count, columns, pitch, (int)r.height, gap);
        ref var location = ref Location;
        if (location.Pitch > 0 && (location.Pitch != pitch || location.Columns != columns))
        {
            int first = (int)location.Offset / location.Pitch * location.Columns;
            location.Offset = first / columns * pitch;
        }
        location.Pitch = pitch;
        location.Columns = columns;
        if (reveal) location.Offset = grid.Reveal(items.IndexOf(selected), location.Offset);
        reveal = false;
        location.Offset = BeginRows(r, grid, location.Offset, 1);
        StockKind clicked = null, hovered = null;
        try
        {
            int end = grid.After(location.Offset);
            for (int i = grid.First(location.Offset); i < end; i++)
            {
                var rect = new Rect(i % columns * cellWidth, i / columns * pitch, cellWidth - gap, pitch - gap);
                var kind = items[i];
                if (Mouse.IsOver(rect)) hovered = kind;
                if (Tile(rect, kind, kind == hovered)) clicked = kind;
            }
        }
        finally { Widgets.EndScrollView(); }
        if (clicked != null) Select(selected == clicked ? null : clicked);
        PageControls(footer, grid, ref location.Offset, items.Count, hovered);
    }

    private void Select(StockKind kind)
    {
        selected = kind;
        Location.Selection = kind?.Def;
        materialPage = 0;
        reveal = kind != null;
        BuildBreakdown();
    }

    private bool Tile(Rect r, StockKind kind, bool over)
    {
        if (over) TooltipHandler.TipRegion(r, kind.Tip);
        if (Paint)
        {
            bool active = kind == selected;
            Widgets.DrawBoxSolidWithOutline(r, over ? Hover : active ? Selected : Slot, active ? Blue : Border);
            float bottom = r.yMax - 25;
            if (!view.Compact)
            {
                bottom -= 18;
                Label(new Rect(r.x + 2, bottom, r.width - 4, 19), kind.Name, Soft, fit: true);
            }
            float side = Mathf.Clamp(bottom - r.y - 15, 0, view.Compact ? 38 : 48);
            Item(new Rect(r.center.x - side / 2, r.y + 16 + (bottom - r.y - 16 - side) / 2, side, side), kind.Entries[0].Stack);
            Label(new Rect(r.x + 1, r.yMax - 26, r.width - 2, 24), kind.Units, Color.white, GameFont.Small, fit: true);
            float w = 21 + 7 * kind.Stacks.Length;
            var badge = new Rect(r.xMax - w - 3, r.y + 2, w, 17);
            Widgets.DrawBoxSolid(badge, Well);
            Layers(badge.x + 3, badge.y + 7);
            Label(new Rect(badge.x + 16, badge.y - 2, w - 16, 20), kind.Stacks, Blue);
            if (kind.Pin >= 0) Star(new Vector2(r.x + 10, r.y + 10), Gold, 6);
            if (kind.Locked > 0)
            {
                bool wrap = kind.Pin >= 0 && badge.x < r.x + 35;
                Lock(r.x + (kind.Pin < 0 || wrap ? 5 : 21), r.y + (wrap ? 21 : 4));
            }
            if (active) Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 2, r.width, 2), Blue);
        }
        return Widgets.ButtonInvisible(r, false);
    }

    private void PageControls(Rect r, StockLayout grid, ref float offset, int total, StockKind hover)
    {
        Left(new Rect(r.x + 2, r.y, r.width - 278, 30), hover == null ? T(Section.ToString()) :
            hover.Name + " · " + "RFE_Stock_Units".Translate(hover.Units) + " · " + T("Stacks") + " " + hover.Stacks, Soft, GameFont.Tiny);
        float x = r.xMax - 269;
        if (Button(new Rect(x, r.y, 31, 29), "|<", enabled: offset > 0, tip: T("First"))) offset = 0;
        if (Button(new Rect(x + 35, r.y, 31, 29), "<", enabled: offset > 0, tip: T("Previous"))) offset = grid.Clamp(offset - grid.Page);
        Label(new Rect(x + 66, r.y, 137, 29), "RFE_Stock_Range".Translate(grid.First(offset) + 1, grid.After(offset), total), Color.white);
        if (Button(new Rect(x + 203, r.y, 31, 29), ">", enabled: offset < grid.End, tip: T("Next"))) offset = grid.Clamp(offset + grid.Page);
        if (Button(new Rect(x + 238, r.y, 31, 29), ">|", enabled: offset < grid.End, tip: T("Last"))) offset = grid.End;
    }
}
