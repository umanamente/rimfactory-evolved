using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

internal static class WagonCommands
{
    internal static IEnumerable<Gizmo> Commands(Wagon w)
    {
        if (w.Faction != Faction.OfPlayer) yield break;
        var drive = new Command_Action
        {
            defaultLabel = "RFE_WagonMove".Translate(),
            defaultDesc = "RFE_WagonMoveDesc".Translate(),
            icon = w.def.uiIcon,
            action = () => Find.Targeter.BeginTargeting(new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false, canTargetItems = false },
                t => { if (w.Spawned && w.Map == Find.CurrentMap) w.Fleet.Order(w, t.Cell); })
        };
        if (w.Queue.Count > 0) drive.Disable("RFE_WagonFitting".Translate());
        yield return drive;
        if (w.Destination.IsValid) yield return new Command_Action
        {
            defaultLabel = "RFE_WagonStop".Translate(),
            defaultDesc = "RFE_WagonStop".Translate(),
            icon = TexCommand.ClearPrioritizedWork,
            action = () => w.Fleet.Order(w, IntVec3.Invalid)
        };
        if (w.Network) yield return new Command_Toggle
        {
            defaultLabel = "RFE_WagonDrive".Translate(),
            defaultDesc = "RFE_WagonDriveDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Wagons/CaravanIcon"),
            isActive = () => w.Drive,
            toggleAction = () => SetDrive(w, !w.Drive)
        };
        if (w.Level(Module.Clearing) > 0) yield return ClearCommand(w, () =>
        {
            w.ClearRoad = !w.ClearRoad;
            w.Fleet.RouteSettingsChanged(w);
        });
        if (w.DroneCapacity > 0) yield return new Command_Toggle
        {
            defaultLabel = "RFE_WagonDronesEnabled".Translate(),
            defaultDesc = "RFE_WagonDronesHelp".Translate(),
            icon = PRFDefOf.PRF_DroneModule.uiIcon,
            isActive = () => w.DronesEnabled,
            toggleAction = () => { w.DronesEnabled = !w.DronesEnabled; w.Changed(); }
        };
    }
    internal static Command_Toggle ClearCommand(Wagon w, Action toggle) => new()
    {
        defaultLabel = "RFE_WagonClearRoad".Translate(),
        defaultDesc = "RFE_WagonClearRoadHelp".Translate(),
        icon = ThingDefOf.WoodLog.uiIcon,
        isActive = () => w.ClearRoad,
        toggleAction = toggle
    };
    internal static void SetDrive(Wagon w, bool value)
    {
        w.Drive = value; w.Fleet.Order(w, IntVec3.Invalid);
    }
}

public abstract class WagonTab : ITab
{
    protected Wagon Selected => SelThing as Wagon;
    protected float Width => size.x - 26;
    protected Vector2 Scroll;
    private readonly Dictionary<object, string> buffers = [];
    public override bool IsVisible => Selected != null;
    protected override void UpdateSize() => size = new Vector2(Math.Min(690, Verse.UI.screenWidth - 22), Mathf.Min(496, PaneTopY - 30));
    public override void OnOpen() { base.OnOpen(); Scroll = default; buffers.Clear(); }
    public override void Notify_ClearingAllMapsMemory() { base.Notify_ClearingAllMapsMemory(); buffers.Clear(); }
    protected static string T(string key) => ("RFE_Wagon" + key).Translate();
    protected static void Label(float x, float y, float w, string text)
    {
        var area = new Rect(x, y, w, 28);
        Widgets.Label(area, text.Truncate(w)); TooltipHandler.TipRegion(area, text);
    }
    protected static bool Button(float x, float y, float width, string text) => Widgets.ButtonText(new Rect(x, y, width, 28), text);
    protected static bool Check(float x, float y, float width, string key, ref bool value)
    {
        bool old = value; Widgets.CheckboxLabeled(new Rect(x, y, width, 27), T(key), ref value); return old != value;
    }
    protected bool Number(object key, float x, float y, float width, ref int num, int max)
    {
        int old = num;
        string buffer = buffers.GetValueOrDefault(key, num.ToString());
        Widgets.TextFieldNumeric(new Rect(x, y, width, 27), ref num, ref buffer, 0, max);
        buffers[key] = buffer;
        return old != num;
    }
    protected void StartList(float y, int rows, float step = 34)
    {
        var area = new Rect(13, y, Width, Math.Max(24, size.y - y - 10));
        Widgets.BeginScrollView(area, ref Scroll, new Rect(0, 0, Width - 19, rows * step));
    }
    protected static void Move<TItem>(List<TItem> list, int i, int step)
    {
        int j = i + step;
        if (j >= 0 && j < list.Count) (list[i], list[j]) = (list[j], list[i]);
    }
    protected override void FillTab()
    {
        if (Selected is not { Spawned: true } w) return;
        var old = Text.Anchor; var font = Text.Font;
        try { Text.Anchor = TextAnchor.MiddleLeft; Text.Font = GameFont.Small; Panel(w); }
        finally { Text.Anchor = old; Text.Font = font; }
    }
    protected abstract void Panel(Wagon w);
}

public sealed class Tab_WagonSupply : WagonTab
{
    private string search = "";
    private static ThingDef[] materials;
    public Tab_WagonSupply() => labelKey = "RFE_WagonSupply";
    public override void OnOpen() { base.OnOpen(); search = ""; }
    protected override void Panel(Wagon w)
    {
        bool changed = Check(13, 10, 150, "Enabled", ref w.Enabled);
        changed |= Check(183, 10, 180, "Automatic", ref w.Auto);
        Check(385, 10, Math.Min(228, Width - 380), "Advanced", ref w.Advanced);
        int slot = 0;
        float box = Math.Min(75, (Width - 8) / w.Capacity);
        foreach (var t in w.Cargo)
        {
            if (slot >= w.Capacity) break;
            var r = new Rect(13 + box * slot++, 46, box - 4, 57);
            Widgets.DrawBoxSolid(r, new Color(.14f, .22f, .24f));
            Widgets.ThingIcon(new Rect(r.x + 4, r.y + 3, 34, 34), t);
            Label(r.x + 5, r.y + 30, box - 10, t.stackCount.ToString());
            TooltipHandler.TipRegion(r, t.LabelCap);
        }
        for (; slot < w.Capacity; slot++) Widgets.DrawBox(new Rect(13 + box * slot, 46, box - 4, 57));
        Label(22 + box * slot, 53, Math.Max(10, Width - box * slot - 10), "RFE_WagonLoad".Translate(w.slotGroup.HeldThingsCount, w.Capacity));
        float y = 113;
        if (w.Advanced)
        {
            changed |= Check(13, y, 129, "Plans", ref w.UsePlans);
            changed |= Check(157, y, 132, "Frames", ref w.UseFrames);
            if (Button(303, y, 158, T("Policy" + w.Policy))) { w.Policy = (w.Policy + 1) % 3; changed = true; }
            if (Button(472, y, Width - 462, ("StoragePriority" + w.settings.Priority).Translate().CapitalizeFirst()))
            {
                Find.WindowStack.Add(new FloatMenu(Enum.GetValues<StoragePriority>().Where(p => p != StoragePriority.Unstored)
                    .Select(p => new FloatMenuOption(("StoragePriority" + p).Translate().CapitalizeFirst(), () => { w.settings.Priority = p; w.Changed(); })).ToList()));
            }
            y += 33;
        }
        Label(13, y, 84, T("Radius"));
        int radius = Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(99, y + 6, 176, 20), w.Radius, 4, 30));
        if (radius != w.Radius) { w.Radius = radius; changed = true; }
        Label(285, y, 44, w.Radius.ToString());
        Label(340, y, 79, T("Search"));
        string q = Widgets.TextField(new Rect(421, y, Width - 411, 28), search);
        if (q != search) { search = q; Scroll = default; }
        y += 32;
        Label(15, y, 232, T("Material")); Label(246, y, 68, T("Target")); Label(319, y, 58, T("Min")); Label(389, y, 66, T("Max"));
        Label(466, y, Width - 455, T("Order"));
        materials ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.category == ThingCategory.Item && d.stackLimit > 0 && d.EverStorable(false)
           && (d.IsStuff || d.thingCategories?.Any(c => c.defName is "ResourcesRaw" or "Manufactured" or "StoneBlocks" or "Components") == true
           || d.defName.StartsWith("PRF_", StringComparison.Ordinal))).OrderBy(d => d.label).ToArray();
        var rows = w.Pins.Select(p => p.Material).Concat(w.Targets.Keys).Concat(materials).Distinct()
            .Where(d => string.IsNullOrWhiteSpace(search) || (d.label ?? d.defName).Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToList();
        StartList(y + 32, rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            float row = i * 34;
            if (row + 34 < Scroll.y || row > Scroll.y + size.y - y) continue;
            var d = rows[i];
            Widgets.ThingIcon(new Rect(0, row, 28, 28), d);
            Label(34, row, 190, d.LabelCap);
            if (w.Enabled && w.Pins.Any(p => p.Material == d) && !w.Targets.ContainsKey(d))
                Label(234, row, 64, ("! " + T("FullPins")).Colorize(Color.yellow));
            else Label(234, row, 64, w.Targets.GetValueOrDefault(d).ToString());
            int index = w.Pins.FindIndex(p => p.Material == d);
            if (index >= 0)
            {
                var pin = w.Pins[index];
                changed |= Number((pin, 0), 305, row, 63, ref pin.Minimum, w.Capacity * d.stackLimit);
                changed |= Number((pin, 1), 375, row, 63, ref pin.Maximum, w.Capacity * d.stackLimit);
                pin.Maximum = Math.Max(1, pin.Maximum); pin.Minimum = Math.Min(pin.Minimum, pin.Maximum);
                if (Button(450, row, 36, "↑")) { Move(w.Pins, index, -1); changed = true; }
                if (Button(490, row, 36, "↓")) { Move(w.Pins, index, 1); changed = true; }
                if (Button(531, row, Width - 556, T("Unpin"))) { w.Pins.RemoveAt(index); changed = true; }
            }
            else
            {
                bool denied = w.Excluded.Contains(d);
                if (Button(305, row, 130, T("Pin")))
                {
                    w.Excluded.Remove(d); w.Pins.Add(new StockPin { Material = d, Maximum = d.stackLimit, Minimum = Math.Min(10, d.stackLimit) });
                    changed = true;
                }
                if (Button(450, row, Width - 474, T(denied ? "Allow" : "Exclude")))
                {
                    if (denied) w.Excluded.Remove(d); else w.Excluded.Add(d); changed = true;
                }
            }
        }
        Widgets.EndScrollView();
        if (changed) w.Changed();
    }
}

public sealed class Tab_WagonNetwork : WagonTab
{
    public Tab_WagonNetwork() => labelKey = "RFE_WagonNetwork";
    public override bool IsVisible => Selected is { Network: true };
    protected override void Panel(Wagon w)
    {
        bool drive = w.Drive;
        if (Check(13, 12, 242, "Drive", ref drive)) WagonCommands.SetDrive(w, drive);
        if (Check(285, 12, 229, "Wireless", ref w.Wireless)) w.Changed();
        Label(535, 12, 110, w.Links.Count + " / " + w.LinkLimit);
        float head = 48;
        if (w.HasGateway)
        {
            if (Check(13, head, 180, "SendEnabled", ref w.SendEnabled)) w.Changed();
            if (Button(201, head, 190, T("SendFilter"))) Find.WindowStack.Add(new WagonFilterWindow(w, null));
            Label(402, head, Width - 390, "RFE_WagonSendQueue".Translate(w.QueuedStacks, Math.Min(w.InputSlots, w.Capacity)));
            head += 32;
            Check(13, head, 200, "Advanced", ref w.Advanced);
            head += 29;
            if (w.Advanced)
            {
                Label(13, head, 210, T("InputSlots"));
                if (Number(w, 228, head, 58, ref w.InputSlots, w.Capacity)) { w.InputSlots = Math.Max(1, w.InputSlots); w.Changed(); }
                if (Button(298, head, Width - 292, T("ReleaseSurplus"))) w.ReleaseNetworkSurplus();
                head += 32;
            }
        }
        Label(13, head, Width, T(w.Wireless && !w.Links.Any(w.Valid) ? "NoLink" : "NetworkHelp"));
        head += 32;
        Label(13, head, 258, T("Source")); Label(283, head, 104, T("Reserve")); Label(396, head, 240, T("Order"));
        head += 30;
        var stores = w.Links.Select(l => l.Store).Concat(w.Map.listerBuildings.allBuildingsColonist.Where(Wagon.Supplies)).Where(s => s != null && !s.Destroyed).Distinct().ToList();
        if (stores.Count == 0) Label(13, head + 10, Width, T("NoSources"));
        float rowHeight = w.HasGateway ? 74 : 50;
        StartList(head, stores.Count, rowHeight);
        int i = 0;
        foreach (var store in stores)
        {
            float y = i++ * rowHeight;
            int id = w.Links.FindIndex(l => l.Store == store);
            Widgets.ThingIcon(new Rect(1, y, 35, 35), store);
            Label(43, y, 218, ((IRenameable)store).RenamableLabel + " " + store.Position.ToString());
            if (id < 0)
            {
                if (w.Links.Count < w.LinkLimit && Button(385, y, 218, T("Link")))
                {
                    w.Links.Add(new SupplyLink { Store = store, Direction = w.HasGateway ? LinkDirection.Both : LinkDirection.Receive });
                    w.Changed();
                }
                continue;
            }
            var link = w.Links[id];
            if (link.Receives && Number(link, 269, y, 99, ref link.Reserve, 999999)) w.Changed();
            else if (!link.Receives) Label(269, y, 99, "—");
            if (Button(382, y, 38, "↑")) { Move(w.Links, id, -1); w.Changed(); }
            if (Button(425, y, 38, "↓")) { Move(w.Links, id, 1); w.Changed(); }
            if (Button(468, y, 104, T(!link.Enabled ? "Off" : w.Valid(link) ? "Online" : "Offline"))) { link.Enabled = !link.Enabled; w.Changed(); }
            if (Button(578, y, 56, "×")) { w.Links.RemoveAt(id); w.Changed(); }
            if (w.HasGateway)
            {
                if (link.SupplyOnly) Label(43, y + 34, Width - 60, T("SupplyOnly"));
                else if (Button(43, y + 34, 135, T("Direction" + link.Direction)))
                {
                    link.Direction = (LinkDirection)(((int)link.Direction + 1) % 3);
                    w.Changed();
                }
                if (link.Sends && w.Advanced)
                {
                    if (Check(193, y + 34, 178, "LimitSend", ref link.LimitSend)) w.Changed();
                    if (link.LimitSend && Button(385, y + 34, 212, T("SendFilter")))
                        Find.WindowStack.Add(new WagonFilterWindow(w, link));
                }
            }
        }
        Widgets.EndScrollView();
    }
}

internal sealed class WagonFilterWindow : Window
{
    private readonly Wagon wagon;
    private readonly SupplyLink link;
    private readonly ThingFilterUI.UIState state = new();
    internal WagonFilterWindow(Wagon w, SupplyLink l)
    {
        wagon = w; link = l;
        doCloseX = closeOnClickedOutside = forcePause = true;
        absorbInputAroundWindow = true;
    }
    public override Vector2 InitialSize => new(420, 530);
    public override void DoWindowContents(Rect inRect)
    {
        Widgets.Label(new Rect(0, 0, inRect.width - 30, 30), "RFE_WagonSendFilter".Translate());
        var filter = link?.SendFilter ?? wagon.SendFilter;
        ThingFilterUI.DoThingFilterConfigWindow(new Rect(0, 34, inRect.width, inRect.height - 34),
            state, filter, wagon.def.building.fixedStorageSettings?.filter, 8);
    }
    public override void PostClose() { base.PostClose(); wagon.Changed(); }
}

public sealed class Tab_WagonUpgrades : WagonTab
{
    public Tab_WagonUpgrades() => labelKey = "RFE_WagonUpgrades";
    protected override void Panel(Wagon w)
    {
        Label(13, 8, Width, "RFE_WagonSlots".Translate(w.Installed.Count, w.Queue.Count));
        if (!WagonDefs.RFE_WagonUpgrades.IsFinished) { Label(13, 42, Width, T("Research")); return; }
        if (w.Queue.Count > 0)
        {
            Label(13, 41, 462, T("Fitting") + "  " + T("Module" + w.Queue[0]));
            if (Button(505, 41, 141, T("Cancel")))
            {
                w.CancelService();
            }
        }
        var list = Enum.GetValues<Module>().Where(m => Price.Limit(m, w.Network) > 0).ToArray();
        StartList(79, list.Length, 76);
        int i = 0;
        foreach (var m in list)
        {
            float y = i++ * 76;
            int limit = Price.Limit(m, w.Network), level = w.Level(m), queued = w.Queue.Count(q => q == m);
            Label(3, y, 224, T("Module" + m) + "  " + level + (queued > 0 ? " +" + queued : "") + " / " + limit);
            int next = Math.Min(level + queued + 1, limit);
            var effect = m == Module.Steering ? T("Turn" + next) :
                m == Module.DroneBay ? "RFE_WagonDroneLevel".Translate(next, 6 + next * 6) : T("Effect" + m);
            Label(230, y, 255, effect);
            if (level + queued < limit &&
                w.UpgradeResearched(m, level + queued + 1) && Button(494, y, 142, T("Install")))
            {
                w.Queue.Add(m); w.Fleet.Order(w, IntVec3.Invalid); w.Changed();
            }
            if (m == Module.DroneBay && level + queued < limit && !w.UpgradeResearched(m, level + queued + 1))
                Label(494, y, 142, Wagon.DroneResearch(level + queued + 1).LabelCap);
            Text.Font = GameFont.Tiny;
            Label(3, y + 31, Width - 29, WagonConstruction.Bill(WagonConstruction.Invoice(WagonDefs.RFE_WagonService, 0, m)));
            Text.Font = GameFont.Small;
            Widgets.DrawLineHorizontal(0, y + 67, Width - 22);
        }
        Widgets.EndScrollView();
    }
}

public sealed class Tab_WagonDrones : WagonTab
{
    public Tab_WagonDrones() => labelKey = "RFE_WagonDrones";
    public override bool IsVisible => Selected is { DroneCapacity: > 0 };

    protected override void Panel(Wagon w)
    {
        if (Check(13, 10, 220, "DronesEnabled", ref w.DronesEnabled)) w.Changed();
        Label(251, 10, Width - 235, "RFE_WagonDroneLevel".Translate(w.DroneCapacity, w.DroneRadius));
        Label(13, 46, Width, "RFE_WagonDroneCounts".Translate(w.DronesDocked, w.DronesAway, w.DronesLost));
        Label(13, 78, Width, T(w.Destination.IsValid && w.DronesAway > 0 ? "WaitingDrones" : "DronesHelp"));
        int row = 0;
        StartList(114, w.DroneCapacity + 1, 43);
        foreach (var drone in w.LaunchedDrones)
        {
            float y = row++ * 43;
            Widgets.ThingIcon(new Rect(1, y, 35, 35), drone);
            Label(43, y, 220, drone.LabelCap);
            var status = drone.CurJobDef == WagonDefs.RFE_WagonDroneDeliver ? "DroneDelivering" :
                drone.CurJobDef == WagonDefs.RFE_WagonDroneWait ? "DroneWaiting" : "DroneReturning";
            Label(273, y, Width - 290, T(status));
        }
        for (int i = 0; i < w.DronesDocked; i++)
        {
            float y = row++ * 43;
            Widgets.ThingIcon(new Rect(1, y, 35, 35), PRFDefOf.PRF_DroneModule);
            Label(43, y, Width - 60, T("DroneDocked"));
        }
        if (w.DronesLost > 0)
        {
            float y = row * 43;
            Label(3, y, 260, T("DroneLost") + " × " + w.DronesLost);
            if (Button(273, y, Width - 290, T("ReplaceDrone")) && !w.ReplaceLostDrone())
                Messages.Message(T("DroneModuleNeeded"), w, MessageTypeDefOf.RejectInput, false);
        }
        Widgets.EndScrollView();
    }
}
