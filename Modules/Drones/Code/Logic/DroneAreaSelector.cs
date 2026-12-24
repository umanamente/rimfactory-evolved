using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

public class DroneAreaSelector : Designator
{
    public Action<Area> SelectAction;

    public override void ProcessInput(Event ev)
    {
        var onChoice = SelectAction;
        if (onChoice == null || !CheckCanInteract()) return;
        var stationMap = Map;
        if (stationMap == null) return;

        // Bind the menu to this station. The null choice clears its restriction.
        AreaUtility.MakeAllowedAreaListFloatMenu(area =>
        {
            if (Map == stationMap && (area == null || area.Map == stationMap))
                onChoice(area);
        }, addNullAreaOption: true, addManageOption: false, map: stationMap);
    }

    public override AcceptanceReport CanDesignateCell(IntVec3 loc)
    {
        var allowed = Designator_AreaAllowed.SelectedArea;
        return allowed != null && allowed.Map == Map && loc.InBounds(Map) && !allowed[loc];
    }

    public override void SelectedUpdate() { }
}
