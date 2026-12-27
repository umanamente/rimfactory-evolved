using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// The settings of one wagon: a short list, and a page for everything that needs more room.
internal sealed partial class WagonWindow
{
    private enum Page { List, Materials, Storages, More }
    private string search = "";
    private static ThingDef[] materials;

    private void OpenPage(Page to)
    {
        page = to;
        picking = false;
        search = "";
        paneScroll = default;
        paneHeight = 0;
    }

    private void SettingsPane(Rect area, Wagon w)
    {
        if (page == Page.List) { SettingsList(area, w); return; }
        // The way back is always in the same corner.
        string back = T("SettingsTab");
        var key = new Rect(area.x, area.y, Width(back) + 44, 36);
        if (Button(key, "")) { OpenPage(picking ? Page.Materials : Page.List); return; }
        Chevron(new Vector2(key.x + 15, key.center.y), false, Paper, 5);
        Label(new Rect(key.x + 27, key.y, key.width - 32, key.height), back, Paper);
        string title = T(page == Page.More ? "More" : page == Page.Storages ? "Storages" : picking ? "AddMaterial" : "Materials");
        Label(new Rect(key.xMax + 14, key.y, area.xMax - key.xMax - 14, key.height), title, Paper, font: GameFont.Medium);
        var body = new Rect(area.x, area.y + 48, area.width, area.height - 48);
        if (picking) { Picker(body, w); return; }
        Scroll(body, () =>
        {
            bool changed = page switch { Page.Materials => MaterialsPage(w), Page.Storages => StoragesPage(w), _ => MorePage(w) };
            if (changed) w.Changed();
        });
    }

    private void SettingsList(Rect area, Wagon w)
    {
        float y = area.y, height = Low ? 54 : 62;
        if (Row(Module.Hold, T("Materials"), !w.Enabled ? T("Off") : string.Join(", ", w.Pins.Select(p => p.Material.LabelCap.ToString()).DefaultIfEmpty(T(w.Auto ? "OnlyNearby" : "Off"))), Soft)) OpenPage(Page.Materials);
        if (w.Network)
        {
            var stores = w.Links.Where(l => l.Store is { Destroyed: false }).Select(l => Name(l.Store)).ToList();
            if (Row(Module.Receiver, T("Storages"), stores.Count == 0 ? T("NoneLinked") : string.Join(", ", stores), stores.Count == 0 ? Amber : Soft)) OpenPage(Page.Storages);
            if (Row(Module.Steering, T("DriveSites"), T(w.Drive ? "GoesItself" : "StaysPut"), Soft, w.Drive, tip: T("DriveDesc"))) w.SetAutomatic(!w.Drive);
        }
        if (Row(Module.Clearing, T("CutTrees"), T("ValueClearing" + (w.ClearRoad ? 1 : 0)), Soft, w.ClearRoad, Module.Clearing, T("ClearRoadHelp"))) w.SetClearing(!w.ClearRoad);
        bool lost = w.DronesLost > 0;
        string drones = !w.DronesEnabled ? T("Off") : lost || w.DronesAway > 0 ? T("DroneCounts", w.DronesDocked, w.DronesAway, w.DronesLost) : T("DronesReady", w.DronesDocked);
        if (Row(Module.DroneBay, T("DronesEnabled"), drones, lost ? Amber : Soft, w.DronesEnabled, Module.DroneBay, T("DronesHelp"))) { w.DronesEnabled = !w.DronesEnabled; w.Changed(); }

        string more = T("More");
        var link = new Rect(area.x, y + 2, Width(more) + 40, 32);
        bool hot = Mouse.IsOver(link);
        Label(new Rect(link.x + 12, link.y, link.width - 30, link.height), more, hot ? Paper : Soft);
        Chevron(new Vector2(link.xMax - 12, link.center.y + 1), true, hot ? Paper : Soft, 4);
        if (Press(link)) OpenPage(Page.More);

        bool Row(Module icon, string title, string text, Color color, bool? on = null, Module? needs = null, string tip = null)
        {
            var row = new Rect(area.x, y, area.width, height);
            y += height + 6;
            bool locked = needs is { } m && w.Level(m) == 0;
            Box(row, Mouse.IsOver(row) ? Tone(0x1F3039) : Card, null, 4);
            GUI.DrawTexture(new Rect(row.x + 12, row.center.y - 20, 40, 40), WagonTextures.Of(icon), ScaleMode.ScaleToFit);
            float width = row.width - 66 - 76;
            Label(new Rect(row.x + 66, row.center.y - 23, width, 24), title, Paper);
            if (locked) (text, color) = (T("NeedsUpgrade", T("Module" + needs)), Amber);
            Label(new Rect(row.x + 66, row.center.y, width, 22), text, color);
            if (on is { } value) Pill(new Rect(row.xMax - 62, row.center.y - 12, 46, 24), value && !locked, !locked);
            else Chevron(new Vector2(row.xMax - 39, row.center.y), true, Soft, 7);
            if (tip != null) TooltipHandler.TipRegion(row, tip);
            if (!Press(row)) return false;
            if (!locked) return true;
            // The row leads to the upgrade that is missing.
            settings = false;
            module = needs.Value;
            return false;
        }
    }

    private static void Swap<TItem>(List<TItem> list, int i, int j) => (list[i], list[j]) = (list[j], list[i]);

    // The heads of a table. The columns are given by their right edges.
    private void Heads(string name, params (string Text, float Center, float Width)[] columns)
    {
        var row = Next(20, 4);
        float left = columns.Length > 0 ? columns.Min(c => c.Center - c.Width / 2) : column;
        Label(new Rect(row.x + 10, row.y, left - 14, row.height), name, Soft, font: GameFont.Tiny);
        foreach (var (text, center, width) in columns)
            Label(new Rect(center - width / 2, row.y, width, row.height), text, Soft, TextAnchor.MiddleCenter, GameFont.Tiny);
    }

    // The end of a table row: one place up, and out of the list.
    private (bool Up, bool Remove) Ends(Rect row, int index, string remove)
    {
        var up = new Rect(row.xMax - 66, row.y, 30, row.height);
        var cross = new Rect(row.xMax - 36, row.y, 32, row.height);
        Cross(cross.center, 5, Mouse.IsOver(cross) ? Paper : Soft);
        TooltipHandler.TipRegion(cross, remove);
        if (index > 0)
        {
            Mark(WagonTextures.Up, up.center, 18, Mouse.IsOver(up) ? Paper : Soft);
            TooltipHandler.TipRegion(up, T("MoveUp"));
        }
        return (index > 0 && Press(up), Press(cross));
    }

    private bool MaterialsPage(Wagon w)
    {
        bool changed = false;
        float low = column - 262, high = column - 134;
        if (w.Pins.Count > 0) Heads(T("OnBoard"), (T("RefillBelow"), low, 124), (T("RefillTo"), high, 124));
        for (int i = 0; i < w.Pins.Count; i++)
        {
            var pin = w.Pins[i];
            var def = pin.Material;
            var row = Next(44, 5);
            bool full = w.Enabled && w.Spawned && !w.Targets.ContainsKey(def) && w.Targets.Count > 0;
            Box(row, Card, null, 4);
            Widgets.ThingIcon(new Rect(row.x + 9, row.y + 7, 30, 30), def);
            float room = low - 40 - row.x - 47;
            Label(new Rect(row.x + 47, row.y, room, full ? 26 : row.height), def.LabelCap, Paper);
            if (full)
            {
                Label(new Rect(row.x + 47, row.y + 22, room, 18), T("NoSlot"), Amber, font: GameFont.Tiny);
                TooltipHandler.TipRegion(new Rect(row.x, row.y, room + 47, row.height), T("FullPins"));
            }
            int most = w.Capacity * def.stackLimit;
            int from = Number("RFE_low" + i, new Rect(low - 35, row.y + 6, 70, 32), pin.Minimum, 0, most, false);
            int to = Number("RFE_high" + i, new Rect(high - 35, row.y + 6, 70, 32), pin.Maximum, 1, most, false);
            if (from != pin.Minimum) { (pin.Minimum, pin.Maximum) = (from, Math.Max(from, pin.Maximum)); changed = true; }
            else if (to != pin.Maximum) { (pin.Minimum, pin.Maximum) = (Math.Min(pin.Minimum, to), to); changed = true; }
            var (up, remove) = Ends(row, i, T("Remove"));
            if (up) { Swap(w.Pins, i, i - 1); changed = true; }
            if (remove) { w.Pins.RemoveAt(i); changed = true; }
        }
        if (Add(T("AddMaterial"))) { picking = true; paneScroll = default; }

        if (Switch(T("BringNearby"), w.Auto, T("Automatic"))) { w.Auto = !w.Auto; changed = true; }
        if (!w.Auto) return changed;
        var reach = Next(34, 10);
        Label(new Rect(reach.x, reach.y, reach.width - 260, reach.height), T("SiteRadius"), Paper);
        int radius = Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(reach.xMax - 250, reach.y + 8, 170, 22), w.Radius, 4, 30));
        Label(new Rect(reach.xMax - 74, reach.y, 74, reach.height), T("Cells", w.Radius), Paper, TextAnchor.MiddleRight);
        if (radius != w.Radius) { w.Radius = radius; changed = true; }

        // What the sites need now. A click pins a material or bans it.
        var near = w.Enabled ? w.Targets.Keys.Where(d => !w.Pins.Any(p => p.Material == d)).ToList() : [];
        var all = near.Concat(w.Excluded).ToList();
        const float cell = 92;
        int fit = Mathf.Max(1, Mathf.FloorToInt((column + 6) / (cell + 6)));
        Rect line = default;
        for (int i = 0; i < all.Count; i++)
        {
            if (i % fit == 0) line = Next(38, 6);
            var def = all[i];
            bool banned = i >= near.Count;
            var box = new Rect(line.x + i % fit * (cell + 6), line.y, cell, line.height);
            Box(box, Mouse.IsOver(box) ? Tone(0x1F3039) : Card, null, 4);
            Widgets.ThingIcon(new Rect(box.x + 6, box.y + 5, 28, 28), def, alpha: banned ? .4f : 1);
            if (banned) Cross(new Vector2(box.x + 60, box.center.y), 5, Red);
            else Label(new Rect(box.x + 40, box.y, cell - 46, box.height), w.Targets[def].ToString(), Paper);
            TooltipHandler.TipRegion(box, def.LabelCap + (banned ? "\n" + T("NeverCarried") : ""));
            if (!Press(box)) continue;
            List<FloatMenuOption> menu = banned
                ? [new(T("Allow"), () => { w.Excluded.Remove(def); w.Changed(); })]
                : [new(T("AlwaysCarry"), () => { Pin(w, def); w.Changed(); }), new(T("NeverCarry"), () => { w.Excluded.Add(def); w.Changed(); })];
            Find.WindowStack.Add(new FloatMenu(menu));
        }
        return changed;
    }

    private bool Add(string label, bool enabled = true, string tip = null)
    {
        var row = Next(34, 14);
        var key = new Rect(row.x, row.y, Mathf.Min(Width(label) + 48, row.width), row.height);
        bool pressed = Button(key, "", enabled, tip: tip);
        var ink = enabled ? Paper : Edge;
        Mark(WagonTextures.Add, new Vector2(key.x + 18, key.center.y), 16, ink);
        Label(new Rect(key.x + 32, key.y, key.width - 36, key.height), label, ink);
        return pressed;
    }

    private static void Pin(Wagon w, ThingDef def)
    {
        w.Excluded.Remove(def);
        w.Pins.Add(new StockPin { Material = def, Maximum = def.stackLimit, Minimum = Math.Min(10, def.stackLimit) });
    }

    private void Picker(Rect area, Wagon w)
    {
        const string id = "RFE_search";
        var box = new Rect(area.x, area.y, area.width, 34);
        bool focused = GUI.GetNameOfFocusedControl() == id;
        if (focused) typing = id;
        else if (typing == id) typing = null;
        Box(box, Dark, focused ? Amber : Edge);
        GUI.color = Soft;
        GUI.DrawTexture(new Rect(box.x + 8, box.y + 8, 18, 18), TexButton.Search);
        GUI.color = Color.white;
        if (search == "" && !focused) Label(new Rect(box.x + 34, box.y, box.width - 40, box.height), T("Search"), Soft);
        string text = Entry(id, new Rect(box.x + 30, box.y, box.width - 34, box.height), search, 40, TextAnchor.MiddleLeft);
        if (text != search) { search = text; paneScroll = default; }
        materials ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.category == ThingCategory.Item && d.stackLimit > 0 && d.EverStorable(false)
            && (d.IsStuff || d.thingCategories?.Any(c => c.defName is "ResourcesRaw" or "Manufactured" or "StoneBlocks" or "Components") == true
            || d.defName.StartsWith("PRF_", StringComparison.Ordinal))).OrderBy(d => d.label).ToArray();
        Scroll(new Rect(area.x, area.y + 44, area.width, area.height - 44), () =>
        {
            foreach (var def in materials)
            {
                if (w.Pins.Any(p => p.Material == def) || search != "" &&
                    (def.label ?? def.defName).IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                var row = Next(36, 3);
                if (row.yMax < paneScroll.y || row.y > paneScroll.y + area.height) continue;
                Box(row, Mouse.IsOver(row) ? KeyHot : Card);
                Widgets.ThingIcon(new Rect(row.x + 8, row.y + 4, 28, 28), def);
                Label(new Rect(row.x + 46, row.y, row.width - 140, row.height), def.LabelCap, Paper);
                Label(new Rect(row.xMax - 96, row.y, 86, row.height), w.MapHeld.resourceCounter.GetCount(def).ToString("N0"), Soft, TextAnchor.MiddleRight);
                if (!Press(row)) continue;
                Pin(w, def);
                OpenPage(Page.Materials);
                w.Changed();
                break;
            }
        });
    }

    private static string Name(Building store) => (store as IRenameable)?.RenamableLabel ?? store.LabelCap;

    private bool StoragesPage(Wagon w)
    {
        bool changed = false, power = w.Level(Module.PowerLink) > 0, gateway = w.HasGateway;
        // The columns from the right: the leftover, the direction, power and materials.
        float x = column - 76, leave = x - 46, way = 0, watts = 0;
        x -= 96;
        if (gateway) { way = x - 48; x -= 100; }
        if (power) { watts = x - 34; x -= 68; }
        float goods = x - 38;
        x -= 78;
        if (w.Links.Count > 0)
        {
            var heads = new List<(string, float, float)> { (T("Materials"), goods, 76), (T("LeaveInStorage"), leave, 94) };
            if (power) heads.Add((T("Power"), watts, 66));
            Heads(T("AskOrder"), [.. heads]);
        }
        for (int i = 0; i < w.Links.Count; i++)
        {
            var link = w.Links[i];
            if (link.Store is not { Destroyed: false } store) continue;
            var row = Next(44, 5);
            bool online = w.Reachable(link);
            Box(row, Card, null, 4);
            var name = new Rect(row.x + 10, row.y, 16, row.height);
            Label(name, (i + 1).ToString(), Soft);
            Label(new Rect(name.xMax + 4, row.y, x - name.xMax - 8, online ? row.height : 26), Name(store), Paper);
            if (!online) Label(new Rect(name.xMax + 4, row.y + 22, x - name.xMax - 8, 18), T("Offline"), Amber, font: GameFont.Tiny);
            if (Check(new Vector2(goods, row.center.y), link.Enabled, T("Materials"))) { link.Enabled = !link.Enabled; changed = true; }
            if (power && Check(new Vector2(watts, row.center.y), link.Power, T("Power"))) link.Power = !link.Power;
            if (gateway) Direction(new Rect(way - 46, row.y + 6, 92, 32), link);
            if (link.Receives)
            {
                int reserve = Number("RFE_keep" + i, new Rect(leave - 35, row.y + 6, 70, 32), link.Reserve, 0, 999999, false);
                if (reserve != link.Reserve) { link.Reserve = reserve; changed = true; }
            }
            var (up, remove) = Ends(row, i, T("Unlink"));
            if (up) { Swap(w.Links, i, i - 1); changed = true; }
            if (remove) { w.Links.RemoveAt(i); changed = true; }
        }

        bool room = w.Links.Count < w.LinkLimit;
        var free = w.MapHeld.listerBuildings.allBuildingsColonist.Where(Wagon.Supplies).Where(s => !w.Links.Any(l => l.Store == s)).OrderBy(Name, StringComparer.CurrentCulture).ToList();
        if (free.Count == 0) { if (w.Links.Count == 0) Note(T("NoSources")); }
        else if (Add(T("LinkStorage"), room, room ? null : T("LinksFull")))
            Find.WindowStack.Add(new FloatMenu(free.Select(store => new FloatMenuOption(Name(store), () =>
            {
                if (w.Links.Count >= w.LinkLimit) return;
                w.Links.Add(new SupplyLink { Store = store, Direction = w.HasGateway ? LinkDirection.Both : LinkDirection.Receive });
                w.Changed();
            }, store.def)).ToList()));
        if (gateway)
        {
            if (Switch(T("SendEnabled"), w.SendEnabled, w.Spawned ? T("SendQueue", w.QueuedStacks, Math.Min(w.InputSlots, w.Capacity)) : null)) { w.SendEnabled = !w.SendEnabled; changed = true; }
            if (w.SendEnabled && Button(Option(T("SendFilter")), T("Choose"))) Find.WindowStack.Add(new WagonFilterWindow(w, null));
        }
        return changed;

        void Direction(Rect rect, SupplyLink link)
        {
            if (link.SupplyOnly)
            {
                Label(rect, T("DirectionReceive"), Soft, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(rect, T("SupplyOnly"));
                return;
            }
            if (!Button(rect, T("Direction" + link.Direction), link.Enabled)) return;
            var menu = Enum.GetValues<LinkDirection>().Select(d => new FloatMenuOption(T("Direction" + d), () => { link.Direction = d; w.Changed(); })).ToList();
            if (link.Sends)
            {
                menu.Add(new FloatMenuOption(T("LimitSend") + ": " + (link.LimitSend ? "On" : "Off").Translate(), () => { link.LimitSend = !link.LimitSend; w.Changed(); }));
                if (link.LimitSend) menu.Add(new FloatMenuOption(T("SendFilter"), () => Find.WindowStack.Add(new WagonFilterWindow(w, link))));
            }
            Find.WindowStack.Add(new FloatMenu(menu));
        }
    }

    // What few players change.
    private bool MorePage(Wagon w)
    {
        bool changed = false;
        if (Switch(T("Enabled"), w.Enabled)) { w.Enabled = !w.Enabled; changed = true; }
        if (w.Network && Switch(T("Wireless"), w.Wireless)) { w.Wireless = !w.Wireless; changed = true; }
        if (Switch(T("Plans"), w.UsePlans)) { w.UsePlans = !w.UsePlans; changed = true; }
        if (Switch(T("Frames"), w.UseFrames)) { w.UseFrames = !w.UseFrames; changed = true; }
        if (Button(Option(T("ChooseSites")), T("Policy" + w.Policy)))
            Find.WindowStack.Add(new FloatMenu(Enumerable.Range(0, 3).Select(i => new FloatMenuOption(T("Policy" + i), () => { w.Policy = i; w.Changed(); })).ToList()));
        if (Button(Option(T("HaulPriority")), ("StoragePriority" + w.settings.Priority).Translate().CapitalizeFirst()))
            Find.WindowStack.Add(new FloatMenu(Enum.GetValues<StoragePriority>().Where(p => p != StoragePriority.Unstored)
                .Select(p => new FloatMenuOption(("StoragePriority" + p).Translate().CapitalizeFirst(), () => { w.settings.Priority = p; w.Changed(); })).ToList()));
        if (w.HasGateway)
        {
            var row = Option(T("InputSlots"));
            int slots = Number("RFE_slots", new Rect(row.xMax - 138, row.y, 138, row.height), w.InputSlots, 1, w.Capacity);
            if (slots != w.InputSlots) { w.InputSlots = slots; changed = true; }
            if (Button(Option(T("ReleaseSurplus")), T("Release"))) w.ReleaseNetworkSurplus();
        }
        if (w.DronesLost > 0 && w.Spawned && Button(Option(T("DronesLost") + ": " + w.DronesLost), T("ReplaceDrone"), tip: T("DroneModuleNeeded")) && !w.ReplaceLostDrone())
            Messages.Message(T("DroneModuleNeeded"), w, MessageTypeDefOf.RejectInput, false);
        return changed;
    }
}
