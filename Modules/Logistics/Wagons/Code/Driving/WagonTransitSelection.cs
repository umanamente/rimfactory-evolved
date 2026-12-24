using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// Ethereal transit objects are intentionally excluded from ordinary building
// targeting. Map selection instead tests the actual visible chassis.
[HarmonyPatch(typeof(GenUI), nameof(GenUI.ThingsUnderMouse))]
internal static class WagonTransitSelection
{
    private static void Postfix(Vector3 clickPos, TargetingParameters clickParams, ITargetingSource source, List<Thing> __result)
    {
        if (source != null || !clickParams.mustBeSelectable || !clickParams.canTargetBuildings || Find.CurrentMap == null) return;
        var fleet = Find.CurrentMap.GetComponent<WagonFleet>();
        if (fleet == null || fleet.Moving.Count == 0) return;
        __result.RemoveAll(t => t is WagonTransit);
        int index = 0;
        while (index < __result.Count && __result[index] is Pawn p && (p.DrawPos - clickPos).MagnitudeHorizontal() < .4f) index++;
        foreach (var transit in fleet.Moving)
            if (transit.HitByClick(clickPos)) __result.Insert(index++, transit);
    }
}

// Use the same map-click entry point as drafted pawn orders. Leave normal
// targeters, menus, designators and pawn selections to the game.
[HarmonyPatch(typeof(Selector), "HandleMapClicks")]
internal static class WagonRightClick
{
    private static bool Prefix(Selector __instance)
    {
        var ev = Event.current;
        if (ev == null || ev.type != EventType.MouseDown || ev.button != 1 ||
            Find.CurrentMap == null || Find.WindowStack.MouseObscuredNow ||
            Find.Targeter.IsTargeting || Find.DesignatorManager.SelectedDesignator != null) return true;
        var target = UI.MouseCell();
        if (!target.InBounds(Find.CurrentMap)) return true;
        switch (__instance.SingleSelectedThing)
        {
            case Wagon wagon when wagon.Spawned && wagon.Faction == Faction.OfPlayer:
                wagon.Fleet.Order(wagon, target);
                break;
            case WagonTransit mover when mover.Spawned && mover.Vehicle?.Faction == Faction.OfPlayer:
                mover.ChangeDestination(target);
                break;
            default:
                return true;
        }
        ev.Use();
        return false;
    }
}
