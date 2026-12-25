using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// The settings of one wagon.
internal sealed partial class WagonWindow
{
    private enum Section { Supplies, Storages, Power, Driving, Drones }
    private string search = "";
    private static ThingDef[] materials;

    private static List<Section> Sections(Wagon w) => w.Network
        ? [Section.Supplies, Section.Storages, Section.Power, Section.Driving, Section.Drones]
        : [Section.Supplies, Section.Driving, Section.Drones];

    private static Texture Icon(Section s) => WagonTextures.Of(s switch
    {
        Section.Supplies => Module.Hold, Section.Storages => Module.Receiver, Section.Power => Module.PowerLink,
        Section.Driving => Module.Steering, _ => Module.DroneBay
    });

    private static string Name(Section s) => T(s == Section.Supplies ? "Supply" : s.ToString());

    private static (string Text, Color Color) Summary(Section s, Wagon w) => s switch
    {
        Section.Supplies => w.Enabled ? (T("MaterialsCount", w.Pins.Count), Mint) : (T("Off"), Soft),
        Section.Storages => (T("LinkedOf", w.Links.Count, w.LinkLimit), w.Links.Count > 0 ? Mint : Soft),
        Section.Power => w.TakesPower ? (T("Charging"), Mint) : w.Charge > 0 ? (T("NotCharging"), Soft) : (T("Empty"), Amber),
        Section.Driving => w.Drive ? (T("DriveAuto"), Mint) : (T("DriveManual"), Soft),
        _ => w.DroneCapacity == 0 ? (T("NoDroneBay"), Soft) : w.DronesEnabled ? (T("DronesReady", w.DronesDocked), Mint) : (T("Off"), Soft)
    };

    private void SectionCard(Rect rect, Section s, Wagon w, bool left)
    {
        Card(rect, s == section, left);
        GUI.DrawTexture(new Rect(rect.x + 7, rect.center.y - 19, 38, 38), Icon(s), ScaleMode.ScaleToFit);
        var text = new Rect(rect.x + 53, rect.y + (Low ? 7 : 11), rect.width - 58, 22);
        Label(text, Name(s), Paper);
        var (summary, color) = Summary(s, w);
        Label(new Rect(text.x, text.yMax - 1, text.width, rect.yMax - text.yMax - 4), summary, color, TextAnchor.UpperLeft, GameFont.Tiny);
        if (!Press(rect)) return;
        section = s;
        opened = null;
        picking = false;
        paneScroll = default;
    }

    private void SettingsPane(Rect area, Wagon w)
    {
        if (picking && section == Section.Supplies) { Picker(area, w); return; }
        Scroll(area, () =>
        {
            switch (section)
            {
                case Section.Supplies: SuppliesPane(w); break;
                case Section.Storages: StoragesPane(w); break;
                case Section.Power: PowerPane(w); break;
                case Section.Driving: DrivingPane(w); break;
                default: DronesPane(w); break;
            }
        });
    }

    // A line that opens when it is clicked.
    private bool Item(object id, Rect row, bool dim = false)
    {
        bool open = Equals(opened, id);
        Box(row, Mouse.IsOver(row) ? Tone(0x17252D) : Deep);
        if (open) Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3, row.height), Amber);
        var c = new Vector2(row.xMax - 14, row.center.y);
        float d = open ? -2.5f : 2.5f;
        Widgets.DrawLine(new Vector2(c.x - 5, c.y - d), new Vector2(c.x, c.y + d), Soft, 1.6f);
        Widgets.DrawLine(new Vector2(c.x, c.y + d), new Vector2(c.x + 5, c.y - d), Soft, 1.6f);
        return open;
    }

    // The background of the open part. Its height is known in advance.
    private void Under(float height)
    {
        var rect = new Rect(0, line - 4, column, height + 4);
        Widgets.DrawBoxSolid(rect, Deep);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3, rect.height), Amber);
        line += 2;
    }

    private void Toggle(object id, Rect row)
    {
        if (Press(row)) opened = Equals(opened, id) ? null : id;
    }

    private static void Swap<TItem>(List<TItem> list, int i, int j) => (list[i], list[j]) = (list[j], list[i]);

    private void SuppliesPane(Wagon w)
    {
        bool changed = false;
        Heading(Icon(section), Name(section), T("SlotsUsed", Stacks(w), w.Capacity));
        if (Switch(T("Enabled"), w.Enabled)) { w.Enabled = !w.Enabled; changed = true; }

        Header(T("OnBoard"));
        for (int i = 0; i < w.Pins.Count; i++)
        {
            var pin = w.Pins[i];
            var def = pin.Material;
            var row = Next(42, 4);
            bool open = Item(pin, row), full = w.Enabled && w.Spawned && !w.Targets.ContainsKey(def) && w.Targets.Count > 0;
            Widgets.ThingIcon(new Rect(row.x + 9, row.y + 6, 30, 30), def);
            string count = Held(w, def) + " / " + pin.Maximum;
            float right = Width(count) + 2;
            Label(new Rect(row.x + 47, row.y, row.width - right - 84, full ? 24 : row.height), def.LabelCap, Paper);
            Label(new Rect(row.xMax - 30 - right, row.y, right, row.height), count, Paper, TextAnchor.MiddleRight);
            if (full)
            {
                Label(new Rect(row.x + 47, row.y + 21, row.width - right - 84, 18), T("NoSlot"), Amber, font: GameFont.Tiny);
                TooltipHandler.TipRegion(row, T("FullPins"));
            }
            Toggle(pin, row);
            if (!open) continue;
            Under(116);
            int most = w.Capacity * def.stackLimit;
            int low = NumberRow(T("RefillBelow"), "RFE_low" + i, pin.Minimum, 0, most, 10);
            int high = NumberRow(T("RefillTo"), "RFE_high" + i, pin.Maximum, 1, most, 10);
            if (low != pin.Minimum) { (pin.Minimum, pin.Maximum) = (low, Math.Max(low, pin.Maximum)); changed = true; }
            else if (high != pin.Maximum) { (pin.Minimum, pin.Maximum) = (Math.Min(pin.Minimum, high), high); changed = true; }
            var (move, remove) = Order(i, w.Pins.Count, T("Remove"));
            if (move != 0) { Swap(w.Pins, i, i + move); changed = true; }
            if (remove) { w.Pins.RemoveAt(i); opened = null; changed = true; }
        }
        if (Button(Next(36, 12), T("AddMaterial"))) { picking = true; search = ""; paneScroll = default; }

        if (Switch(T("Automatic"), w.Auto)) { w.Auto = !w.Auto; changed = true; }
        var near = w.Auto && w.Enabled ? w.Targets.Keys.Where(d => !w.Pins.Any(p => p.Material == d)).ToList() : [];
        if (w.Auto && w.Enabled && near.Count == 0) Note(T("NearbyNone"));
        foreach (var def in near)
        {
            var row = Next(38, 4);
            bool open = Item(def, row);
            Widgets.ThingIcon(new Rect(row.x + 9, row.y + 5, 28, 28), def);
            string count = Held(w, def) + " / " + w.Targets[def];
            Label(new Rect(row.x + 47, row.y, row.width - 150, row.height), def.LabelCap, Paper);
            Label(new Rect(row.xMax - 100, row.y, 70, row.height), count, Soft, TextAnchor.MiddleRight);
            Toggle(def, row);
            if (!open) continue;
            Under(42);
            var acts = Next(32);
            float half = (acts.width - 26) / 2;
            if (Button(new Rect(acts.x + 10, acts.y, half, 32), T("AlwaysCarry"))) { Pin(w, def); changed = true; }
            if (Button(new Rect(acts.x + 16 + half, acts.y, half, 32), T("NeverCarry"))) { w.Excluded.Add(def); opened = null; changed = true; }
        }
        for (int i = 0; i < w.Excluded.Count; i++)
        {
            var row = Next(38, 4);
            Box(row, Deep);
            Widgets.ThingIcon(new Rect(row.x + 9, row.y + 5, 28, 28), w.Excluded[i], alpha: .5f);
            Label(new Rect(row.x + 47, row.y, row.width - 152, 22), w.Excluded[i].LabelCap, Soft);
            Label(new Rect(row.x + 47, row.y + 18, row.width - 152, 18), T("NeverCarried"), Soft, font: GameFont.Tiny);
            if (Button(new Rect(row.xMax - 98, row.y + 4, 92, 30), T("Allow"))) { w.Excluded.RemoveAt(i); changed = true; break; }
        }
        line += 4;
        Header(T("SiteRadius"), T("Cells", w.Radius), Paper);
        int radius = Mathf.RoundToInt(Widgets.HorizontalSlider(Next(22, 12), w.Radius, 4, 30));
        if (radius != w.Radius) { w.Radius = radius; changed = true; }

        if (More(w))
        {
            if (Switch(T("Plans"), w.UsePlans)) { w.UsePlans = !w.UsePlans; changed = true; }
            if (Switch(T("Frames"), w.UseFrames)) { w.UseFrames = !w.UseFrames; changed = true; }
            Header(T("ChooseSites"));
            for (int i = 0; i < 3; i++)
                if (Button(Next(32, 5), T("Policy" + i), chosen: w.Policy == i) && w.Policy != i) { w.Policy = i; changed = true; }
            Header(T("HaulPriority"));
            if (Button(Next(32), ("StoragePriority" + w.settings.Priority).Translate().CapitalizeFirst()))
                Find.WindowStack.Add(new FloatMenu(Enum.GetValues<StoragePriority>().Where(p => p != StoragePriority.Unstored)
                    .Select(p => new FloatMenuOption(("StoragePriority" + p).Translate().CapitalizeFirst(), () => { w.settings.Priority = p; w.Changed(); })).ToList()));
        }
        if (changed) w.Changed();
    }

    private static int Held(Wagon w, ThingDef def) => w.Trip is { } trip
        ? trip.Items.Where(t => t.def == def).Sum(t => t.stackCount) : w.Count(def);

    private void Pin(Wagon w, ThingDef def)
    {
        w.Excluded.Remove(def);
        var pin = new StockPin { Material = def, Maximum = def.stackLimit, Minimum = Math.Min(10, def.stackLimit) };
        w.Pins.Add(pin);
        opened = pin;
    }

    private bool More(Wagon w)
    {
        var row = Next(30, 6);
        string text = T("More");
        Label(new Rect(row.x + 20, row.y, row.width - 20, row.height), text, Mouse.IsOver(row) ? Paper : Soft);
        var c = new Vector2(row.x + 8, row.center.y);
        if (w.Advanced)
        {
            Widgets.DrawLine(new Vector2(c.x - 5, c.y - 2.5f), new Vector2(c.x, c.y + 2.5f), Soft, 1.6f);
            Widgets.DrawLine(new Vector2(c.x, c.y + 2.5f), new Vector2(c.x + 5, c.y - 2.5f), Soft, 1.6f);
        }
        else
        {
            Widgets.DrawLine(new Vector2(c.x - 2.5f, c.y - 5), new Vector2(c.x + 2.5f, c.y), Soft, 1.6f);
            Widgets.DrawLine(new Vector2(c.x + 2.5f, c.y), new Vector2(c.x - 2.5f, c.y + 5), Soft, 1.6f);
        }
        if (Press(row)) w.Advanced = !w.Advanced;
        return w.Advanced;
    }

    // Buttons that change the place in a list or take the entry out of it.
    private (int Move, bool Remove) Order(int index, int count, string label)
    {
        var row = Next(32, 10);
        int move = 0;
        if (Arrow(new Rect(row.x + 10, row.y, 34, 32), true, index > 0)) move = -1;
        if (Arrow(new Rect(row.x + 50, row.y, 34, 32), false, index < count - 1)) move = 1;
        float width = Mathf.Clamp(Width(label) + 24, 80, 170);
        return (move, Button(new Rect(row.xMax - 10 - width, row.y, width, 32), label));
    }

    private void Picker(Rect area, Wagon w)
    {
        const string id = "RFE_search";
        GUI.BeginGroup(area);
        Label(new Rect(0, 0, area.width - 100, 32), T("AddMaterial"), Paper, font: GameFont.Medium);
        if (Button(new Rect(area.width - 92, 0, 92, 32), "Back".Translate())) { picking = false; paneScroll = default; }
        var box = new Rect(0, 42, area.width, 34);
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
        GUI.EndGroup();
        materials ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.category == ThingCategory.Item && d.stackLimit > 0 && d.EverStorable(false)
            && (d.IsStuff || d.thingCategories?.Any(c => c.defName is "ResourcesRaw" or "Manufactured" or "StoneBlocks" or "Components") == true
            || d.defName.StartsWith("PRF_"))).OrderBy(d => d.label).ToArray();
        Scroll(new Rect(area.x, area.y + 86, area.width, area.height - 86), () =>
        {
            foreach (var def in materials)
            {
                if (w.Pins.Any(p => p.Material == def) || search != "" &&
                    (def.label ?? def.defName).IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                var row = Next(36, 3);
                if (row.yMax < paneScroll.y || row.y > paneScroll.y + area.height) continue;
                Box(row, Mouse.IsOver(row) ? KeyHot : Deep);
                Widgets.ThingIcon(new Rect(row.x + 8, row.y + 4, 28, 28), def);
                Label(new Rect(row.x + 46, row.y, row.width - 130, row.height), def.LabelCap, Paper);
                Label(new Rect(row.xMax - 86, row.y, 78, row.height), w.MapHeld.resourceCounter.GetCount(def).ToString("N0"), Soft, TextAnchor.MiddleRight);
                if (!Press(row)) continue;
                Pin(w, def);
                picking = false;
                paneScroll = default;
                w.Changed();
                break;
            }
        });
    }

    private static string Name(Building store) => (store as IRenameable)?.RenamableLabel ?? store.LabelCap;

    private void StoragesPane(Wagon w)
    {
        bool changed = false, power = w.Level(Module.PowerLink) > 0;
        Heading(Icon(section), Name(section), T("LinkedOf", w.Links.Count, w.LinkLimit));
        if (Switch(T("Wireless"), w.Wireless)) { w.Wireless = !w.Wireless; changed = true; }
        if (w.Links.Count > 1) Note(T("AskOrder"));
        for (int i = 0; i < w.Links.Count; i++)
        {
            var link = w.Links[i];
            if (link.Store is not { Destroyed: false } store) continue;
            var row = Next(48, 4);
            bool open = Item(link, row), online = w.Reachable(link);
            Label(new Rect(row.x + 12, row.y, 18, row.height), (i + 1).ToString(), Soft);
            Label(new Rect(row.x + 34, row.y + 4, row.width - 66, 22), Name(store), Paper);
            string uses = string.Join(" · ", new[] { link.Enabled ? T("Materials") : null, power && link.Power ? T("Power") : null }.Where(s => s != null));
            Label(new Rect(row.x + 34, row.y + 25, row.width - 66, 19), !online ? T("Offline") : uses == "" ? T("NotUsed") : uses, online ? Soft : Amber, font: GameFont.Tiny);
            Toggle(link, row);
            if (!open) continue;
            bool direction = w.HasGateway && link.Enabled && !link.SupplyOnly, limits = direction && link.Sends && w.Advanced;
            Under(42 + (power ? 0 : 30) + (direction ? 38 : 0) + (limits ? link.LimitSend ? 78 : 40 : 0) + (link.Receives ? 38 : 0) + (w.HasGateway && link.SupplyOnly ? 36 : 0) + 42);
            var use = Next(32, power ? 8 : 4);
            float half = (use.width - 26) / 2;
            if (Button(new Rect(use.x + 10, use.y, half, 32), T("Materials"), chosen: link.Enabled)) { link.Enabled = !link.Enabled; changed = true; }
            if (Button(new Rect(use.x + 16 + half, use.y, half, 32), T("Power"), power, chosen: power && link.Power)) link.Power = !link.Power;
            if (!power) Upgrade(new Rect(10, line, column - 20, 24), Module.PowerLink);
            if (!power) line += 32;
            if (w.HasGateway && link.SupplyOnly) Label(Indent(Next(32, 4)), T("SupplyOnly"), Soft, font: GameFont.Tiny);
            if (direction)
            {
                var seg = Indent(Next(32, 6));
                float third = (seg.width - 10) / 3;
                for (int k = 0; k < 3; k++)
                    if (Button(new Rect(seg.x + k * (third + 5), seg.y, third, 32), T("Direction" + (LinkDirection)k), chosen: (int)link.Direction == k))
                    { link.Direction = (LinkDirection)k; changed = true; }
            }
            if (limits)
            {
                var row2 = Indent(Next(32, 8));
                Label(new Rect(row2.x, row2.y, row2.width - 56, 32), T("LimitSend"), Paper);
                Pill(new Rect(row2.xMax - 46, row2.y + 4, 46, 24), link.LimitSend, true);
                if (Press(row2)) { link.LimitSend = !link.LimitSend; changed = true; }
                if (link.LimitSend && Button(Indent(Next(32, 6)), T("SendFilter"))) Find.WindowStack.Add(new WagonFilterWindow(w, link));
            }
            if (link.Receives)
            {
                int reserve = NumberRow(T("LeaveInStorage"), "RFE_keep" + i, link.Reserve, 0, 999999, 10);
                if (reserve != link.Reserve) { link.Reserve = reserve; changed = true; }
            }
            var (move, remove) = Order(i, w.Links.Count, T("Unlink"));
            if (move != 0) { Swap(w.Links, i, i + move); changed = true; }
            if (remove) { w.Links.RemoveAt(i); opened = null; changed = true; }
        }

        bool room = w.Links.Count < w.LinkLimit;
        var free = w.MapHeld.listerBuildings.allBuildingsColonist.Where(Wagon.Supplies).Where(s => !w.Links.Any(l => l.Store == s)).OrderBy(Name, StringComparer.CurrentCulture).ToList();
        if (free.Count > 0)
        {
            line += 4;
            Header(T("OtherStorages"));
            if (!room) Note(T("LinksFull"));
        }
        else if (w.Links.Count == 0) Note(T("NoSources"));
        foreach (var store in free)
        {
            var row = Next(40, 4);
            Box(row, Deep);
            Widgets.ThingIcon(new Rect(row.x + 7, row.y + 5, 30, 30), store);
            Label(new Rect(row.x + 44, row.y, row.width - 152, row.height), Name(store), Paper);
            if (Button(new Rect(row.xMax - 102, row.y + 4, 96, 32), T("Link"), room))
            {
                w.Links.Add(new SupplyLink { Store = store, Direction = w.HasGateway ? LinkDirection.Both : LinkDirection.Receive });
                changed = true;
            }
        }
        if (w.HasGateway)
        {
            line += 6;
            if (Switch(T("SendEnabled"), w.SendEnabled)) { w.SendEnabled = !w.SendEnabled; changed = true; }
            if (Button(Next(34), T("SendFilter"))) Find.WindowStack.Add(new WagonFilterWindow(w, null));
            if (w.Spawned) Note(T("SendQueue", w.QueuedStacks, Math.Min(w.InputSlots, w.Capacity)));
            if (More(w))
            {
                int slots = NumberRow(T("InputSlots"), "RFE_slots", w.InputSlots, 1, w.Capacity);
                if (slots != w.InputSlots) { w.InputSlots = slots; changed = true; }
                if (Button(Next(34), T("ReleaseSurplus"))) w.ReleaseNetworkSurplus();
            }
        }
        if (changed) w.Changed();
    }

    private static Rect Indent(Rect rect) => new(rect.x + 10, rect.y, rect.width - 20, rect.height);

    // A line that leads to an upgrade that is not installed yet.
    private void Upgrade(Rect rect, Module needed)
    {
        bool hot = Mouse.IsOver(rect);
        string text = T("NeedsUpgrade", T("Module" + needed));
        Label(rect, text, hot ? Amber : Soft, font: GameFont.Tiny);
        Text.Font = GameFont.Tiny;
        float width = Mathf.Min(rect.width, Text.CalcSize(text).x);
        Text.Font = GameFont.Small;
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.center.y + 8, width, 1), hot ? Amber : Edge);
        if (Press(rect)) GoTo(needed);
    }

    private void GoTo(Module needed)
    {
        settings = false;
        module = needed;
        paneScroll = default;
    }

    // The game connects devices to conduits within this distance.
    private const int ConduitReach = 6;

    private void PowerPane(Wagon w)
    {
        bool charging = w.TakesPower, full = w.Charge >= WagonPower.Capacity - .01f;
        // A full battery takes half a day at full power.
        int ticks = Mathf.CeilToInt((WagonPower.Capacity - w.Charge) / WagonPower.Gain(WagonPower.Watts, 1));
        Heading(Icon(section), Name(section), full ? T("PowerFull") : charging ? T("PowerIn", ticks.ToStringTicksToPeriod()) :
            T(w.Charge > 0 ? "NotCharging" : "Empty"), full || charging ? Mint : w.Charge > 0 ? Soft : Amber);
        var box = Next(72, 14);
        Box(box, Deep);
        float half = box.width / 2;
        for (int i = 0; i < 2; i++)
        {
            var part = new Rect(box.x + i * half + 6, box.y + 8, half - 12, 20);
            Label(part, T(i == 0 ? "OnBattery" : "OnChemfuel"), Soft, TextAnchor.MiddleCenter, GameFont.Tiny);
            Label(new Rect(part.x, part.yMax, part.width, 34), T("Cells", Mathf.FloorToInt((i == 0 ? w.Charge : w.Tank.Fuel) * w.Range)),
                i == 0 ? Volt : Fuel, TextAnchor.MiddleCenter, GameFont.Medium);
        }
        Header(T("ChargesFrom"));
        bool wire = w.Trip?.Charging ?? w.OnWire, near = wire || w.Spawned && w.Socket.connectParent != null;
        Pair(T("Conduits", ConduitReach), T(wire ? "InUse" : near ? "Ready" : "OutOfReach"), wire ? Mint : Soft);
        if (w.Level(Module.PowerLink) == 0)
        {
            Pair(T("LinkedStorages"), "");
            line -= 28;
            Upgrade(new Rect(column * .45f, line, column * .55f, 26), Module.PowerLink);
            line += 30;
        }
        else
        {
            foreach (var link in w.Links.Where(l => l.Power && l.Store is { Destroyed: false }))
                Pair(Name(link.Store), T(w.PowerSource == link.Store ? "InUse" : w.Reachable(link) ? "Ready" : "Offline"), w.PowerSource == link.Store ? Mint : w.Reachable(link) ? Soft : Amber);
            if (!w.Links.Any(l => l.Power))
            {
                line += 6;
                if (Button(Next(34), T("ChooseStorages"))) section = Section.Storages;
            }
        }
        line += 8;
        Note(T("BatteryFirst"));
    }

    private void DrivingPane(Wagon w)
    {
        Heading(Icon(section), Name(section), T(w.Drive ? "GoesItself" : "StaysPut"));
        if (w.Network && Switch(T("Drive"), w.Drive, T("DriveDesc"))) w.SetAutomatic(!w.Drive);
        bool cutter = w.Level(Module.Clearing) > 0;
        if (Switch(T("CutTrees"), w.ClearRoad, T("ClearRoadHelp"), cutter ? null : T("NeedsUpgrade", T("ModuleClearing")))) w.SetClearing(!w.ClearRoad);
        line += 4;
        foreach (var m in new[] { Module.Engine, Module.Jacks, Module.Tank, Module.Steering })
            Pair(T("What" + m), Effect(m, w.Level(m), w.Network));
    }

    private void DronesPane(Wagon w)
    {
        int bay = w.DroneCapacity;
        Heading(Icon(section), Name(section), bay > 0 ? T("DronesAt", bay, w.DroneRadius) : T("NoDroneBay"));
        if (bay == 0)
        {
            Note(T("DronesWork"));
            if (Button(Next(38), T("SeeUpgrade"))) GoTo(Module.DroneBay);
            return;
        }
        if (Switch(T("DronesEnabled"), w.DronesEnabled, T("DronesHelp"))) { w.DronesEnabled = !w.DronesEnabled; w.Changed(); }
        Pair(T("DroneDocked"), w.DronesDocked.ToString());
        Pair(T("DronesFlying"), w.DronesAway.ToString());
        Pair(T("DronesLost"), w.DronesLost.ToString(), w.DronesLost > 0 ? Amber : null);
        line += 8;
        foreach (var drone in w.LaunchedDrones)
        {
            var row = Next(40, 4);
            Box(row, Deep);
            Widgets.ThingIcon(new Rect(row.x + 6, row.y + 4, 32, 32), drone);
            Label(new Rect(row.x + 46, row.y, row.width - 52, row.height), T(drone.CurJobDef == WagonDefs.RFE_WagonDroneDeliver ? "DroneDelivering" :
                drone.CurJobDef == WagonDefs.RFE_WagonDroneWait ? "DroneWaiting" : "DroneReturning"), Paper);
        }
        if (w.DronesLost > 0 && w.Spawned && Button(Next(36), T("ReplaceDrone"), tip: T("DroneModuleNeeded")) && !w.ReplaceLostDrone())
            Messages.Message(T("DroneModuleNeeded"), w, MessageTypeDefOf.RejectInput, false);
        if (w.Destination.IsValid && w.DronesAway > 0) Note(T("WaitingDrones"));
    }
}
