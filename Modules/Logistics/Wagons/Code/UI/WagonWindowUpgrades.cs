using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// The upgrades of one wagon and their queue.
internal sealed partial class WagonWindow
{
    private static (Module[] Left, Module[] Right) Modules(bool network) => network
        ? ([Module.Hold, Module.Engine, Module.Steering, Module.Jacks, Module.Tank, Module.Clearing],
           [Module.Receiver, Module.Controller, Module.Gateway, Module.NetworkRefuel, Module.PowerLink, Module.DroneBay])
        : ([Module.Hold, Module.Engine, Module.Steering, Module.Jacks], [Module.Tank, Module.Tyres, Module.Clearing, Module.DroneBay]);

    private static int Total(Wagon w)
    {
        var (left, right) = Modules(w.Network);
        return left.Concat(right).Sum(m => Price.Limit(m, w.Network));
    }

    private static string Effect(Module m, int level, bool network) => m switch
    {
        Module.Hold => Gain.Slots(level, network).ToString(),
        Module.Engine => Gain.Speed(level).ToString("0.0"),
        Module.Jacks => T("Seconds", (Gain.Setup(level) / 60f).ToString("0.0")),
        Module.Tank => Gain.Range(level).ToString(),
        Module.Receiver => T("Seconds", (Gain.Interval(level) / 60f).ToString("0.0#")),
        Module.Controller => Gain.Links(level).ToString(),
        Module.Steering => T("Turn" + level),
        Module.DroneBay when level > 0 => T("DronesAt", level, Gain.DroneRadius(level)),
        _ => T("Value" + m + level)
    };

    private void ModuleCard(Rect rect, Module m, Wagon w, bool left)
    {
        Card(rect, m == module, left);
        float icon = Mathf.Min(37, rect.height - 10);
        GUI.DrawTexture(new Rect(rect.x + 7, rect.center.y - icon / 2, icon, icon), WagonTextures.Of(m), ScaleMode.ScaleToFit);
        int limit = Price.Limit(m, w.Network), level = w.Level(m), queued = w.Queue.Count(q => q == m);
        float x = rect.x + icon + 13, width = rect.xMax - x - 4;
        Label(new Rect(x, rect.y + 2, width, rect.height - 14), T("Module" + m), Paper);
        for (int i = 0; i < limit; i++)
        {
            var pip = new Rect(x + i * 21, rect.yMax - 11, 18, 5);
            Box(pip, i < level ? Mint : Tone(0x50636D), null, 1);
            if (i < level || i >= level + queued) continue;
            for (int j = 0; j < 3; j++) Widgets.DrawBoxSolid(new Rect(pip.x + 1 + j * 6, pip.y, 4, pip.height), Amber);
        }
        TooltipHandler.TipRegion(rect, () => T("Module" + m) + "\n" + T("LevelOf", level, limit) +
            (queued > 0 ? "\n" + T("InQueue", queued) : ""), 681240 + (int)m);
        if (!Press(rect)) return;
        module = m;
        paneScroll = default;
    }

    private void UpgradePane(Rect area, Wagon w)
    {
        GUI.BeginGroup(area);
        try
        {
            (column, line) = (area.width, 0);
            int limit = Price.Limit(module, w.Network), level = w.Level(module), queued = w.Queue.Count(q => q == module), next = level + queued;
            Heading(WagonTextures.Of(module), T("Module" + module), T("LevelOf", level, limit) +
                (queued > 0 ? " · " + T("InQueue", queued) : ""), queued > 0 ? Amber : Soft);
            Header(T("What" + module));
            var box = Next(Low ? 56 : 72, Low ? 6 : 12);
            Box(box, Deep);
            if (next >= limit)
            {
                Value(box, T(queued > 0 ? "AfterQueue" : "Now"), limit, Mint);
                Note(T(queued > 0 ? "LastQueued" : "AllInstalled"));
                return;
            }
            float half = (box.width - 30) / 2;
            Value(new Rect(box.x, box.y, half, box.height), T(queued > 0 ? "AfterQueue" : "Now"), next, Paper);
            Value(new Rect(box.xMax - half, box.y, half, box.height), T("Level", next + 1), next + 1, Mint);
            var c = box.center;
            Widgets.DrawLine(new Vector2(c.x - 8, c.y), new Vector2(c.x + 7, c.y), Soft, 1.6f);
            Widgets.DrawLine(new Vector2(c.x + 2, c.y - 5), new Vector2(c.x + 8, c.y), Soft, 1.6f);
            Widgets.DrawLine(new Vector2(c.x + 2, c.y + 5), new Vector2(c.x + 8, c.y), Soft, 1.6f);

            var cost = WagonConstruction.Invoice(WagonDefs.RFE_WagonService, 0, module);
            var counter = w.MapHeld.resourceCounter;
            var missing = cost.Where(x => counter.GetCount(x.thingDef) < x.count).ToList();
            Header(T("Cost"), missing.Count == 0 ? T("AllInStorage") : T("NotEnough", missing.Count), missing.Count == 0 ? Mint : Amber);
            float cell = (column - 6) / 2, height = Low ? 40 : 48;
            for (int i = 0; i < cost.Count; i++)
            {
                if (i % 2 == 0) Next(height, 6);
                var rect = new Rect(i % 2 * (cell + 6), line - height - 6, cell, height);
                var (def, count) = (cost[i].thingDef, cost[i].count);
                int have = counter.GetCount(def);
                Box(rect, Deep);
                Widgets.ThingIcon(new Rect(rect.x + 5, rect.center.y - 14, 28, 28), def);
                string number = count.ToString("N0");
                float right = Width(number) + 2;
                Label(new Rect(rect.x + 38, rect.y + 2, rect.width - right - 50, height - 4), def.LabelCap, Soft, font: GameFont.Tiny);
                Label(new Rect(rect.xMax - right - 8, rect.y, right, height), number, have < count ? Red : Paper, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(rect, () => def.LabelCap + "\n" + T("Have", have.ToString("N0"), count.ToString("N0")), 681300 + i);
            }

            var button = new Rect(0, area.height - 42, area.width, 42);
            if (!w.UpgradeResearched(module, next + 1))
            {
                var project = WagonDefs.RFE_WagonUpgrades.IsFinished ? Wagon.DroneResearch(next + 1) : WagonDefs.RFE_WagonUpgrades;
                if (Button(button, T("NeedsResearch", project.LabelCap), tip: T("OpenResearch")))
                {
                    Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research);
                    (MainButtonDefOf.Research.TabWindow as MainTabWindow_Research)?.Select(project);
                }
            }
            else if (Button(button, T("AddToQueue", w.Title), main: true)) w.Enqueue(module);
        }
        finally { GUI.EndGroup(); }

        void Value(Rect rect, string caption, int level, Color color)
        {
            Label(new Rect(rect.x + 6, rect.y + (Low ? 3 : 8), rect.width - 12, 20), caption, Soft, TextAnchor.MiddleCenter, GameFont.Tiny);
            string text = Effect(module, level, w.Network);
            Label(new Rect(rect.x + 6, rect.y + (Low ? 21 : 27), rect.width - 12, rect.height - (Low ? 23 : 31)), text, color, TextAnchor.MiddleCenter,
                text.Length > 7 ? GameFont.Small : GameFont.Medium);
        }
    }

    private void QueueBar(Rect area, Wagon w)
    {
        Widgets.DrawBoxSolid(area, Tone(0x1B2830));
        Widgets.DrawBoxSolid(new Rect(area.x, area.y, area.width, 1), Line);
        string title = T("Queue", w.Title);
        float x = area.x + Side, width = Mathf.Min(Width(title) + 2, 220);
        Label(new Rect(x, area.y, width, area.height), title, Paper);
        x += width + 12;
        if (w.Queue.Count == 0)
        {
            Label(new Rect(x, area.y, area.xMax - Side - x, area.height), T("QueueEmpty"), Soft);
            return;
        }
        float room = area.xMax - Side - x - 34;
        for (int i = 0; i < w.Queue.Count; i++)
        {
            var m = w.Queue[i];
            string name = T("Module" + m) + " " + (w.Level(m) + w.Queue.Take(i + 1).Count(q => q == m));
            float chip = Mathf.Min(Width(name) + 66, 190);
            if (chip > room)
            {
                Label(new Rect(x, area.y, 60, area.height), "+" + (w.Queue.Count - i), Amber);
                return;
            }
            var rect = new Rect(x, area.center.y - 17, chip, 34);
            bool working = i == 0 && w.Servicing;
            Box(rect, Tone(0x3B2F1B), working ? Amber : Tone(0x8A6A34));
            GUI.DrawTexture(new Rect(rect.x + 6, rect.y + 5, 24, 24), WagonTextures.Of(m), ScaleMode.ScaleToFit);
            Label(new Rect(rect.x + 36, rect.y, rect.width - 64, rect.height), name, Paper);
            var cross = new Rect(rect.xMax - 28, rect.y, 28, rect.height);
            Cross(cross.center, 4, Mouse.IsOver(cross) ? Paper : Soft);
            TooltipHandler.TipRegion(rect, T(working ? "Fitting" : "Waits"));
            TooltipHandler.TipRegion(cross, T("Remove"));
            if (Press(cross)) { w.Dequeue(i); return; }
            x += chip + 8;
            room -= chip + 8;
        }
        if (room < 120) return;
        bool space = w.Spawned && w.Status == "RFE_WagonServiceSpace";
        Label(new Rect(x + 4, area.y, room + 30, area.height), T(space ? "ServiceSpace" : w.Spawned ? "QueueParked" : "QueueDriving"), space ? Amber : Soft, font: GameFont.Tiny);
    }

    private void FleetView(Rect area)
    {
        Widgets.DrawBoxSolid(area, Pane);
        var r = area.ContractedBy(Side, 12);
        var network = wagons.Where(w => w.Network).ToList();
        string on = T("TurnOn"), off = T("TurnOff"), all = T("AutoAll");
        float x = r.xMax, width = Mathf.Max(80, Mathf.Max(Width(on), Width(off)) + 24);
        if (network.Count > 0)
        {
            if (Button(new Rect(x -= width, r.y + 6, width, 34), off, network.Any(w => w.Drive))) network.ForEach(w => w.SetAutomatic(false));
            if (Button(new Rect(x -= width + 8, r.y + 6, width, 34), on, network.Any(w => !w.Drive), tip: T("DriveDesc")))
                foreach (var w in network.Where(w => !w.Drive)) w.SetAutomatic(true);
            float text = Mathf.Min(Width(all) + 2, 300);
            Label(new Rect(x -= text + 14, r.y + 6, text, 34), all, Soft, TextAnchor.MiddleRight);
        }
        Label(new Rect(r.x, r.y, x - r.x - 10, 28), T("Fleet"), Paper, font: GameFont.Medium);
        Label(new Rect(r.x, r.y + 27, x - r.x - 10, 20), T("FleetSummary", wagons.Count, wagons.Count(w => w.Spawned), wagons.Sum(w => w.Queue.Count)), Soft, font: GameFont.Tiny);

        var list = new Rect(r.x, r.y + 78, r.width, r.yMax - r.y - 78);
        const float step = 72;
        bool bar = wagons.Count * step > list.height;
        float full = list.width - (bar ? 18 : 0);
        string show = T("ShowOnMap");
        float last = Mathf.Clamp(Width(show) + 24, 90, 150);
        // The share of the free width for every column.
        float[] share = [.27f, .2f, .13f, .13f, .08f, .11f, .08f];
        string[] names = [T("Window"), T("State"), T("BatteryName"), T("FuelName"), T("CargoColumn"), T("Upgrades"), T("DriveAuto")];
        var edges = new float[share.Length + 1];
        for (int i = 0; i < share.Length; i++) edges[i + 1] = edges[i] + share[i] * (full - last - 12);
        for (int i = 0; i < names.Length; i++) Label(new Rect(list.x + edges[i] + 10, list.y - 24, edges[i + 1] - edges[i] - 12, 20), names[i], Soft, font: GameFont.Tiny);
        Widgets.BeginScrollView(list, ref fleetScroll, new Rect(0, 0, full, wagons.Count * step));
        for (int i = 0; i < wagons.Count; i++)
        {
            var w = wagons[i];
            var row = new Rect(0, i * step, full, step - 6);
            if (row.yMax < fleetScroll.y || row.y > fleetScroll.y + list.height) continue;
            Rect Cell(int column) => new(edges[column] + 10, row.y, edges[column + 1] - edges[column] - 14, row.height);
            var name = new Rect(row.x, row.y, edges[1], row.height);
            Box(row, Mouse.IsOver(name) ? Tone(0x17252D) : Deep);
            GUI.DrawTexture(new Rect(row.x + 6, row.center.y - 29, 70, 58), WagonTurntable.Portrait(w.Model));
            Label(new Rect(row.x + 84, row.y, edges[1] - 90, row.height), w.Title, Mouse.IsOver(name) ? Amber : Paper);
            if (Press(name)) { fleet = false; Choose(w); }
            var (state, mood) = w.State;
            Label(Cell(1), state, mood == WagonMood.Warning ? Amber : Paper);
            if (w.StateDetails is { } details) TooltipHandler.TipRegion(Cell(1), details);
            if (w.Network) Level(Cell(2), w.Charge, WagonPower.Capacity, Volt);
            else Label(Cell(2), T("ValueDroneBay0"), Soft);
            Level(Cell(3), w.Tank.Fuel, w.Tank.Props.fuelCapacity, Fuel);
            Label(Cell(4), Stacks(w) + " / " + w.Capacity, Paper);
            var upgrades = Cell(5);
            bool queue = w.Queue.Count > 0;
            Label(queue ? new Rect(upgrades.x, upgrades.center.y - 21, upgrades.width, 22) : upgrades, w.Installed.Count + " / " + Total(w), Paper);
            if (queue) Label(new Rect(upgrades.x, upgrades.center.y, upgrades.width, 20), T("Queued", w.Queue.Count), Amber, font: GameFont.Tiny);
            var auto = Cell(6);
            if (w.Network)
            {
                Pill(new Rect(auto.x, auto.center.y - 12, 46, 24), w.Drive, true);
                TooltipHandler.TipRegion(auto, T("DriveDesc"));
                if (Press(auto)) w.SetAutomatic(!w.Drive);
            }
            else Label(auto, "—", Soft);
            if (Button(new Rect(row.xMax - last - 10, row.center.y - 17, last, 34), show)) Show(w);
        }
        Widgets.EndScrollView();

        void Level(Rect rect, float value, float capacity, Color color)
        {
            Label(new Rect(rect.x, rect.center.y - 19, rect.width, 22), Mathf.FloorToInt(value + .01f) + " / " + Mathf.RoundToInt(capacity), Paper);
            Bar(new Rect(rect.x, rect.center.y + 6, Mathf.Min(92, rect.width), 6), value / capacity, color);
        }
    }

    private static int Stacks(Wagon w) => w.Trip is { } trip ? trip.Items.Count() : w.Cargo.Count();
}
