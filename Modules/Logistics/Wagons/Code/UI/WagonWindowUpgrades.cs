using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// The upgrades of one wagon and their queue.
internal sealed partial class WagonWindow
{
    private static readonly Module[] networkModules = [Module.Hold, Module.Engine, Module.Steering, Module.Jacks, Module.Battery, Module.Tank,
        Module.PowerLink, Module.NetworkRefuel, Module.Receiver, Module.Controller, Module.Gateway, Module.Clearing, Module.DroneBay];
    private static readonly Module[] simpleModules = [Module.Hold, Module.Engine, Module.Steering, Module.Jacks, Module.Tank, Module.Tyres, Module.Clearing, Module.DroneBay];

    private static string Effect(Module m, int level, bool network) => m switch
    {
        Module.Hold => Gain.Slots(level, network).ToString(),
        Module.Engine => Gain.Speed(level).ToString("0.0"),
        Module.Jacks => T("Seconds", (Gain.Setup(level) / 60f).ToString("0.0")),
        Module.Tank => Gain.Range(level).ToString(),
        Module.Receiver => T("Seconds", (Gain.Interval(level) / 60f).ToString("0.0#")),
        Module.Battery => T("BatteryAt", (Gain.Battery(level) * WagonPower.WattDaysPerUnit).ToString("N0"), Gain.WireReach(level)),
        Module.Controller => Gain.Links(level).ToString(),
        Module.Steering => T("Turn" + level),
        Module.DroneBay when level > 0 => T("DronesAt", level, Gain.DroneRadius(level)),
        _ => T("Value" + m + level)
    };

    private void UpgradePane(Rect area, Wagon w)
    {
        const float dock = 100, gap = 8, sum = 40;
        var modules = w.Network ? networkModules : simpleModules;
        int rows = (modules.Length + 3) / 4;
        float width = (area.width - 3 * gap) / 4, height = Mathf.Min(98, (area.height - dock - sum - rows * gap) / rows);
        for (int i = 0; i < modules.Length; i++)
            ModuleCard(new Rect(area.x + i % 4 * (width + gap), area.y + i / 4 * (height + gap), width, height), modules[i], w);
        Totals(new Rect(area.x, area.y + rows * (height + gap), area.width, sum - gap), modules, w);
        Dock(new Rect(area.x, area.yMax - dock, area.width, dock), w);
    }

    private static void Level(Rect rect, bool installed, bool queued) =>
        Box(rect, installed ? Mint : queued ? Amber : Ink, installed || queued ? null : Tone(0x5B717C), 2);

    // How much of the wagon is finished, over all upgrades.
    private static void Totals(Rect area, Module[] modules, Wagon w)
    {
        int all = modules.Sum(m => Price.Limit(m, w.Network)), queued = w.Queue.Count, installed = w.Installed.Count, left = Mathf.Max(0, all - installed - queued);
        float x = area.x;
        foreach (var (key, count) in new[] { ("SumInstalled", installed), ("SumQueued", queued), ("SumLeft", left) })
        {
            Level(new Rect(x, area.y + 6, 10, 10), key == "SumInstalled", key == "SumQueued");
            string text = T(key, count);
            Label(new Rect(x + 16, area.y, Width(text) + 4, 22), text, Soft);
            x += Width(text) + 38;
        }
        string total = T("SumAll", all);
        if (x + Width(total) < area.xMax) Label(new Rect(x, area.y, area.xMax - x, 22), total, Soft, TextAnchor.MiddleRight);
        var bar = new Rect(area.x, area.y + 24, area.width, 6);
        Box(bar, Ink, null, 2);
        float share = bar.width / Mathf.Max(1, all);
        if (installed > 0) Box(new Rect(bar.x, bar.y, Mathf.Min(installed, all) * share, bar.height), Mint, null, 2);
        if (queued > 0) Box(new Rect(bar.x + installed * share, bar.y, Mathf.Min(queued, all - installed) * share, bar.height), Amber, null, 2);
    }

    private void ModuleCard(Rect rect, Module m, Wagon w)
    {
        bool chosen = m == module;
        Box(rect, chosen ? Tone(0x33301F) : Mouse.IsOver(rect) ? Tone(0x1F3039) : Card, chosen ? Amber : null, 4, 2);
        const float cell = 25, step = 29;
        int limit = Price.Limit(m, w.Network), level = w.Level(m), queued = w.Queue.Count(q => q == m);
        float cells = limit * step - step + cell, x = rect.center.x - cells / 2, y;
        // On a low screen the picture stands beside the cells.
        if (rect.height < 84)
        {
            float line = rect.height - 30;
            y = rect.y + 25 + (line - 21) / 2;
            x = Mathf.Min(rect.center.x - (cells + line + 8) / 2 + line + 8, rect.xMax - cells - 4);
            GUI.DrawTexture(new Rect(x - line - 8, rect.y + 25, line, line), WagonTextures.Of(m), ScaleMode.ScaleToFit);
            Label(new Rect(rect.x + 4, rect.y + 2, rect.width - 8, 22), T("Module" + m), Paper, TextAnchor.MiddleCenter);
        }
        else
        {
            float icon = Mathf.Min(40, rect.height - 52), top = rect.y + (rect.height - icon - 48) / 2;
            y = top + icon + 26;
            GUI.DrawTexture(new Rect(rect.center.x - icon / 2, top, icon, icon), WagonTextures.Of(m), ScaleMode.ScaleToFit);
            Label(new Rect(rect.x + 4, top + icon + 1, rect.width - 8, 24), T("Module" + m), Paper, TextAnchor.MiddleCenter);
        }
        // One cell for every level. An installed level has a check mark instead of its number.
        for (int i = 0; i < limit; i++)
        {
            var box = new Rect(x + i * step, y, cell, 21).Rounded();
            Level(box, i < level, i < level + queued);
            if (i < level) Mark(WagonTextures.Check, box.center, 17, Ink);
            else Label(box, (i + 1).ToString(), i < level + queued ? Ink : Soft, TextAnchor.MiddleCenter);
        }
        TooltipHandler.TipRegion(rect, () => T("Module" + m) + "\n" + T("LevelOf", level, limit) +
            (queued > 0 ? "\n" + T("InQueue", queued) : ""), 681240 + (int)m);
        if (Press(rect)) module = m;
    }

    // The chosen upgrade: what it gives, what it costs, and one button.
    private void Dock(Rect area, Wagon w)
    {
        Widgets.DrawBoxSolid(new Rect(area.x, area.y, area.width, 1), Line);
        int limit = Price.Limit(module, w.Network), level = w.Level(module), queued = w.Queue.Count(q => q == module), next = level + queued;
        bool done = next >= limit, known = done || w.UpgradeResearched(module, next + 1);
        var project = known ? null : WagonDefs.RFE_WagonUpgrades.IsFinished ? Wagon.DroneResearch(next + 1) : WagonDefs.RFE_WagonUpgrades;
        string act = done ? T(queued > 0 ? "LastQueued" : "AllInstalled") : known ? T("Upgrade") : T("NeedsResearch", project.LabelCap);
        float right = Mathf.Clamp(Width(act) + 32, 150, 250);
        var words = new Rect(area.x, area.y + 10, area.width - right - 16, 28);
        Label(words, T("Module" + module), Paper, font: GameFont.Medium);

        var gain = new Rect(words.x, words.yMax - 2, words.width, 34);
        string what = T("What" + module), now = Effect(module, Mathf.Min(next, limit), w.Network);
        float x = gain.x, name = Mathf.Min(Width(what) + 14, gain.width * .5f);
        Label(new Rect(x, gain.y, name - 10, gain.height), what, Soft);
        x += name;
        float free = gain.xMax - x;
        if (done) Label(new Rect(x, gain.y, free, gain.height), now, Mint);
        else
        {
            string better = Effect(module, next + 1, w.Network);
            float first = Mathf.Min(Width(now) + 2, (free - 32) / 2);
            Label(new Rect(x, gain.y, first, gain.height), now, Paper);
            var c = new Vector2(x + first + 15, gain.center.y);
            Mark(WagonTextures.Arrow, c, 16, Soft);
            Label(new Rect(x + first + 30, gain.y, free - first - 30, gain.height), better, Mint);
        }

        var button = new Rect(area.xMax - right, area.y + 14, right, 44);
        if (done)
        {
            Label(button, act, queued > 0 ? Amber : Mint, TextAnchor.MiddleRight);
            return;
        }
        if (!known)
        {
            if (Button(button, act, tip: T("OpenResearch")))
            {
                Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Research);
                (MainButtonDefOf.Research.TabWindow as MainTabWindow_Research)?.Select(project);
            }
        }
        else if (Button(button, act, main: true)) w.Enqueue(module);

        var cost = WagonConstruction.Invoice(WagonDefs.RFE_WagonService, 0, module);
        var counter = w.MapHeld.resourceCounter;
        x = area.x;
        foreach (var part in cost)
        {
            var (def, count) = (part.thingDef, part.count);
            int have = counter.GetCount(def);
            string number = count.ToString("N0");
            var rect = new Rect(x, area.yMax - 28, Width(number) + 32, 28);
            Widgets.ThingIcon(new Rect(rect.x, rect.y + 2, 24, 24), def);
            Label(new Rect(rect.x + 29, rect.y, rect.width - 28, rect.height), number, have < count ? Red : Paper);
            TooltipHandler.TipRegion(rect, () => def.LabelCap + "\n" + T("Have", have.ToString("N0"), count.ToString("N0")), 681300 + def.shortHash);
            x = rect.xMax + 14;
        }
    }

    /// <summary>The queue of a wagon as small pictures. It is drawn from the bottom of the area up.</summary>
    /// <returns>The top of the list.</returns>
    private float QueueList(Rect area, Wagon w)
    {
        const float chip = 64, height = 34, gap = 5;
        int fit = Mathf.FloorToInt((area.width + gap) / (chip + gap)), rows = Mathf.Min(2, (w.Queue.Count - 1) / fit + 1);
        bool more = w.Queue.Count > rows * fit;
        float top = area.yMax - rows * (height + gap) + gap;
        for (int i = 0; i < Mathf.Min(w.Queue.Count, rows * fit); i++)
        {
            var rect = new Rect(area.x + i % fit * (chip + gap), top + i / fit * (height + gap), chip, height);
            if (more && i == rows * fit - 1)
            {
                Label(rect, "+" + (w.Queue.Count - i), Amber, TextAnchor.MiddleCenter);
                break;
            }
            var m = w.Queue[i];
            bool working = i == 0 && w.Servicing;
            Box(rect, Tone(0x3B2F1B), working ? Amber : Tone(0x8A6A34));
            GUI.DrawTexture(new Rect(rect.x + 6, rect.y + 4, 26, 26), WagonTextures.Of(m), ScaleMode.ScaleToFit);
            var cross = new Rect(rect.xMax - 28, rect.y, 28, rect.height);
            Cross(cross.center, 4, Mouse.IsOver(cross) ? Paper : Soft);
            int level = w.Level(m) + w.Queue.Take(i + 1).Count(q => q == m);
            TooltipHandler.TipRegion(rect, T("Module" + m) + " " + level + "\n" + T(working ? "Fitting" : w.Spawned ? "QueueParked" : "QueueDriving"));
            if (Press(cross)) { w.Dequeue(i); break; }
        }
        Label(new Rect(area.x, top - 25, area.width, 22), T("QueueTitle"), Soft);
        return top - 32;
    }
}
