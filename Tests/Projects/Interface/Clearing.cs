using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    // The sign above a storage unit, the card in each state and the area on the map.
    private IEnumerable<int> Clearing()
    {
        var archive = Place<Building_ColdStoragePowered>("PRF_ColdStorageUnit_I", -14, 9);
        for (int i = 0; i < 3412; i++) archive.GetDirectlyHeldThings().TryAdd(ThingMaker.MakeThing(ThingDefOf.Steel), false);
        // Half of the area lies under a roof.
        foreach (var cell in CellRect.CenteredOn(archive.Position, 9))
            if (cell.InBounds(Map) && cell.x <= archive.Position.x) Map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        var clearing = ((IClearableStorage)archive).Clearing;
        Map.designationManager.AddDesignation(new Designation(archive, DesignationDefOf.Deconstruct));
        // The mark of the game itself, for comparison.
        var wall = (Building)GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall, ThingDefOf.Steel), archive.Position + new IntVec3(-3, 0, 0), Map);
        wall.SetFaction(Faction.OfPlayer);
        Map.designationManager.AddDesignation(new Designation(wall, DesignationDefOf.Deconstruct));
        Find.Selector.ClearSelection();
        Events.Cursor = new Vector2(20, 160);
        Hover = true;
        CameraJumper.TryJump(archive);
        Find.CameraDriver.SetRootPosAndSize(archive.DrawPos, 17);
        yield return 20;
        var sign = ProjectRimFactory.Common.MachineOverlay.Sign(archive);
        Check("clearing-sign", OnScreen(sign) && ClearingCard.Current == null, $"{sign}");
        Shot("clearing-sign", Around(sign, 200));
        yield return 5;

        // The mouse on the sign opens the card. It can cross the gap. Without a click the card closes by itself.
        Events.Cursor = sign.center;
        yield return 8;
        bool opened = ClearingCard.Current != null;
        if (opened)
        {
            Events.Cursor = new Vector2((sign.xMax + ClearingCard.Current.windowRect.xMin) / 2, sign.center.y);
            float wait = Time.realtimeSinceStartup + .8f;
            while (Time.realtimeSinceStartup < wait) yield return 1;
            opened = ClearingCard.Current != null;
        }
        Events.Cursor = new Vector2(20, 160);
        float end = Time.realtimeSinceStartup + 1.5f;
        while (Time.realtimeSinceStartup < end && ClearingCard.Current != null) yield return 1;
        Check("clearing-hover", opened && ClearingCard.Current == null && !Find.TickManager.ForcePaused, $"opened {opened}");

        Click(sign.center);
        yield return 6;
        Events.Cursor = new Vector2(20, 160);
        end = Time.realtimeSinceStartup + 5;
        while (Time.realtimeSinceStartup < end && ClearingCard.Current?.Ready != true) yield return 1;
        yield return 40;
        var card = ClearingCard.Current;
        if (card == null) { Check("clearing-choice", false, "no card"); yield break; }
        var place = card.windowRect;
        Check("clearing-choice", OnScreen(place) && card.Ready, $"{place}, {card.Options.Count} options");
        Shot("clearing-choice", Both(place, sign));
        yield return 5;

        // Nothing moves under the mouse.
        var options = card.Options.ToArray();
        bool still = true;
        foreach (var option in options)
        {
            Events.Cursor = place.position + option.center;
            yield return 5;
            still &= ClearingCard.Current == card && card.windowRect == place && card.Options.SequenceEqual(options);
        }
        Check("clearing-still", still && options.Length == 4, $"{options.Length} options");

        // Far enough away to see the whole circle.
        Find.CameraDriver.SetRootPosAndSize(archive.DrawPos, 42);
        yield return 10;
        Events.Cursor = card.windowRect.position + options[1].center;
        yield return 10;
        Check("clearing-area", card.ShowsArea, "the area is on the map");
        Shot("clearing-area", new Rect(0, 0, Verse.UI.screenWidth, Verse.UI.screenHeight));
        yield return 5;
        Find.CameraDriver.SetRootPosAndSize(archive.DrawPos, 17);
        // The camera glides to its new place, and the card goes with it.
        for (int same = 0, frame = 0; same < 20 && frame < 600; frame++)
        {
            place = card.windowRect;
            yield return 1;
            same = card.windowRect == place ? same + 1 : 0;
        }

        Click(place.position + options[2].center);
        yield return 8;
        Events.Cursor = new Vector2(20, 160);
        yield return 4;
        Check("clearing-ask", card.Options.Count == 2 && archive.StoredItems.Count == 3412 && card.windowRect == place, $"{card.Options.Count} options");
        Shot("clearing-ask", place.ExpandedBy(20));
        yield return 5;
        Click(place.position + card.Options[1].center);
        yield return 8;

        Click(place.position + card.Options[1].center);
        yield return 6;
        Events.Cursor = new Vector2(20, 160);
        bool paused = Find.TickManager.Paused;
        for (int i = 0; i < 250; i++) Find.TickManager.DoSingleTick();
        yield return 8;
        Check("clearing-unload", clearing.Mode == ClearingMode.Unload && archive.StoredItems.Count is > 0 and < 3412 &&
            ClearingCard.Current == card && card.windowRect.size == place.size, $"{archive.StoredItems.Count} left, paused {paused}");
        Shot("clearing-unload", Both(place, sign));
        yield return 5;

        var alert = new Alert_StorageClearing();
        alert.Recalculate();
        Check("clearing-alert", alert.Active && !alert.Label.NullOrEmpty(), $"{alert.Label.Replace("\n", " ")}, {alert.Height:F0} px");
        end = Time.realtimeSinceStartup + 3;
        while (Time.realtimeSinceStartup < end) yield return 1;
        Shot("clearing-alert", new Rect(Verse.UI.screenWidth - 420, 0, 420, Verse.UI.screenHeight));
        yield return 5;

        Click(place.position + card.Options[^1].center);
        yield return 8;
        Check("clearing-cancel", !clearing.Ordered && ClearingCard.Current == null, $"ordered {clearing.Ordered}");
        Hover = false;
        foreach (var item in Map.listerThings.ThingsOfDef(ThingDefOf.Steel).Where(t => t.stackCount == 1).ToArray()) item.Destroy();
        // Colonists already carry some of these stacks. The next check saves the game while it is paused.
        foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray()) pawn.jobs?.StopAll();
        archive.GetDirectlyHeldThings().ClearAndDestroyContents();
        archive.Destroy();
        wall.Destroy();
        yield return 4;
    }

    private static Rect Both(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin) - 60, Mathf.Min(a.yMin, b.yMin) - 40,
        Mathf.Max(a.xMax, b.xMax) + 20, Mathf.Max(a.yMax, b.yMax) + 20);

    private static Rect Around(Rect rect, float side) =>
        new(rect.center.x - side, rect.center.y - side, 2 * side, 2 * side);
}
