using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common;

// Each search keeps one explanation for the device. A successful alternative
// clears the wait, but the skipped stack still has its own hand.
internal struct PickupWait
{
    private Thing item;
    private int until;
    internal readonly bool HasCandidate => item != null;

    // Keep excluded ingredients separate until we know that a bill actually
    // needs them. Unrelated stock in the work area must not get a hand.
    internal static List<Thing> Ingredients(Map map, IEnumerable<Thing> candidates, out List<Thing> busy)
    {
        busy = null;
        var scan = new StockReservations.Scan(map);
        List<Thing> available = [];
        foreach (var candidate in candidates)
        {
            if (scan.Available(candidate)) available.Add(candidate);
            else (busy ??= []).Add(candidate);
        }
        return available;
    }

    internal bool Available(ref StockReservations.Scan scan, Thing candidate, int lifetime = 65)
    {
        if (scan.Available(candidate)) return true;
        Skipped(candidate, lifetime);
        return false;
    }

    internal void Skipped(Thing candidate, int lifetime = 65)
    {
        if (candidate.def.category != ThingCategory.Item || candidate.MapHeld is not { } map) return;
        int expiry = Find.TickManager.TicksGame + lifetime;
        if (candidate.Spawned || candidate.ParentHolder is Building_BeltConveyor)
            map.GetComponent<PickupOverlay>().Mark(candidate, expiry);
        if (item == null || item == candidate || until < Find.TickManager.TicksGame)
        {
            item = candidate;
            until = expiry;
        }
    }

    internal bool Draw(Building machine)
    {
        if (item == null || Event.current.type != EventType.Repaint || machine.Faction != Faction.OfPlayer)
            return false;
        if (until < Find.TickManager.TicksGame || item.Destroyed || item.MapHeld != machine.Map ||
            item.ParentHolder is Pawn_CarryTracker || !StockReservations.Busy(machine.Map, item))
        {
            this = default;
            return false;
        }
        var point = GenMapUI.LabelDrawPosFor(machine, 0f);
        var bounds = machine.OccupiedRect();
        float cell = Find.CameraDriver.CellSizePixels;
        var area = new Rect(point.x - cell * bounds.Width / 2f, point.y - cell * bounds.Height / 2f,
            cell * bounds.Width, cell * bounds.Height);
        if (Mouse.IsOver(area)) machine.Map.GetComponent<PickupOverlay>().HoverDevice(machine, item, area);
        return true;
    }
}

// Only the items actually skipped by Evolved enter this transient map-local list.
// Nothing is saved, and the current reservation is checked even while paused.
[StaticConstructorOnStartup]
internal sealed class PickupOverlay : MapComponent
{
    public PickupOverlay(Map map) : base(map) { }

    private static readonly Texture2D Hand = ContentFinder<Texture2D>.Get("PRFUi/StockPickup");
    private readonly Dictionary<Thing, int> marked = [];
    private readonly List<Thing> expired = [];
    private (Building Machine, Thing Item, Rect Bounds) hovered;

    // Thing overlays run before map components. Give the small hand precedence
    // where its hit area and the neighbouring device overlap.
    internal void HoverDevice(Building machine, Thing item, Rect area) => hovered = (machine, item, area);

    internal void Mark(Thing item, int until)
    {
        if (until > marked.GetValueOrDefault(item)) marked[item] = until;
    }

    public override void MapComponentTick()
    {
        if (marked.Count == 0 || Find.TickManager.TicksGame % 60 != 0) return;
        var scan = new StockReservations.Scan(map);
        foreach (var pair in marked)
            if (pair.Value < Find.TickManager.TicksGame || pair.Key.Destroyed || pair.Key.MapHeld != map ||
                scan.Available(pair.Key))
                expired.Add(pair.Key);
        foreach (var item in expired) marked.Remove(item);
        expired.Clear();
    }

    public override void MapComponentOnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var device = hovered;
        hovered = default;
        if (marked.Count > 0 && Find.CameraDriver.CurrentZoom == CameraZoomRange.Closest &&
            DrawHands(device.Machine)) return;
        if (device.Machine != null) Tip(device.Machine, device.Item, device.Bounds);
    }

    private bool DrawHands(Building hoveredMachine)
    {
        var view = Find.CameraDriver.CurrentViewRect;
        var storage = map.GetComponent<PRFMapComponent>();
        var scan = new StockReservations.Scan(map);
        float cell = Find.CameraDriver.CellSizePixels;
        Thing pointed = null;
        Rect hit = default;
        bool onHand = false;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, .7f);
        try
        {
            foreach (var pair in marked)
            {
                var item = pair.Key;
                if (pair.Value < Find.TickManager.TicksGame || item.MapHeld != map || item.Destroyed) continue;
                var pos = item.PositionHeld;
                if (!view.Contains(pos) || pos.Fogged(map) || scan.Available(item)) continue;
                Vector2 point;
                if (item.Spawned)
                {
                    if (storage.ShouldHideItemsAtPos(pos)) continue;
                    point = GenMapUI.LabelDrawPosFor(item, 0f);
                }
                else if (item.ParentHolder is Building_BeltConveyor belt && !belt.IsUnderground)
                    point = belt.PickupPoint();
                else continue;
                var above = pos + IntVec3.North;
                bool crowded = above.InBounds(map) &&
                    (above.GetEdifice(map) != null || above.GetFirstItem(map) != null);
                float side = Mathf.Clamp((crowded ? .43f : .48f) * cell, 16f, 40f);
                float x = point.x + (crowded ? cell * .47f : 0f);
                float y = point.y - cell * (crowded ? .31f : .49f);
                Rect hand = new(x - side / 2f, y - side * .86f, side, side);
                GUI.DrawTexture(hand, Hand);
                var body = new Rect(point.x - cell * .36f, point.y - cell * .3f, cell * .72f, cell * .8f);
                if (Mouse.IsOver(hand)) (pointed, hit, onHand) = (item, hand, true);
                else if (!onHand && hoveredMachine == null && Mouse.IsOver(body)) (pointed, hit) = (item, body);
            }
        }
        finally { GUI.color = old; }
        if (pointed == null) return false;
        Tip(pointed, pointed, hit);
        return true;
    }

    private static void Tip(Thing subject, Thing item, Rect area)
    {
        if (Find.WindowStack.FloatMenu != null || Find.Targeter.IsTargeting) return;
        var text = subject.LabelCap.ToString().Colorize(ColoredText.TipSectionTitleColor)
            + "\n" + Explain(item, subject != item);
        TooltipHandler.TipRegion(area, new TipSignal(text, unchecked(subject.thingIDNumber * 397 ^ 0x39501)));
    }

    internal static string Explain(Thing item, bool device)
    {
        var map = item.MapHeld;
        Pawn owner = map.physicalInteractionReservationManager.FirstReserverOf(item);
        bool inUse = owner != null;
        Job job = null;
        if (!inUse)
        {
            foreach (var claim in map.reservationManager.ReservationsReadOnly)
            {
                if (claim.Target.Thing != item) continue;
                if (owner != null && (owner != claim.Claimant || job != claim.Job))
                {
                    owner = null;
                    break;
                }
                owner = claim.Claimant;
                job = claim.Job;
            }
        }

        // Mirror StartCarryThing only for the active source of known haul jobs.
        // In particular, count does not describe the other stacks in targetQueueA.
        bool hauling = job != null && owner != null && owner.CurJob == job && job.targetA.Thing == item &&
            (job.def == JobDefOf.HaulToContainer || job.def == JobDefOf.HaulToCell);
        var name = owner is { Spawned: true } && owner.Map == map && !owner.Position.Fogged(map) && !owner.IsHiddenFromPlayer()
            ? owner.LabelShortCap.ToString() : null;
        var info = PickupDescription.Describe(!name.NullOrEmpty(), inUse, item.stackCount,
            hauling ? job.count : 0, hauling ? owner.carryTracker.AvailableStackSpace(item.def) : 0);
        string key = (device ? "RFE.Pickup.Wait." : "RFE.Pickup.Stack.") + info.Message;
        return info.Message switch
        {
            PickupMessage.Unknown => key.Translate(),
            PickupMessage.Count => key.Translate(name, info.Count),
            _ => key.Translate(name)
        };
    }
}
