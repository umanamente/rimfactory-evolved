using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class TunnelConstruction(Map map, IntVec3 entrance, Rot4 facing,
    Designator_Build entranceTool, Designator_Build exit, Designator_Build belt)
{
    private static readonly AccessTools.FieldRef<Designator_Place, Rot4> PlacingRotation =
        AccessTools.FieldRefAccess<Designator_Place, Rot4>("placingRot");

    internal const string EntranceDef = "PRF_Conveyor_Connector_To_UG";
    internal const string ExitDef = "PRF_Conveyor_Connector_To_Floor";
    internal const string BeltDef = "PRF_Conveyor_UG_I";
    internal readonly Designator_Build Exit = exit;
    internal readonly Designator_Build Entrance = entranceTool;
    private readonly List<(IntVec3 Cell, Rot4 Direction, bool Existing)> sections = [];
    private readonly bool instant = DebugSettings.godMode;
    internal string Rejection { get; private set; }

    internal bool Current => Find.CurrentMap == map && Find.DesignatorManager.SelectedDesignator == Exit &&
        instant == DebugSettings.godMode &&
        FindAt(map, entrance, EntranceDef) is { } source && source.Rotation == facing;

    internal static Thing FindAt(Map map, IntVec3 cell, string defName)
    {
        foreach (var thing in cell.GetThingList(map))
            if (thing.Faction == Faction.OfPlayer && BeltConstruction.BeltDef(thing)?.defName == defName)
                return thing;
        return null;
    }

    internal static bool Allowed(Designator_Build tool) => tool is { Visible: true, Disabled: false } &&
        Verse.Current.Game.Rules.DesignatorAllowed(tool);

    internal static T WithRotation<T>(Designator_Build tool, Rot4 direction, Func<T> action)
    {
        var initial = PlacingRotation(tool);
        try
        {
            PlacingRotation(tool) = direction;
            return action();
        }
        finally { PlacingRotation(tool) = initial; }
    }

    internal static Thing PlaceSection(Designator_Build tool, Map map, IntVec3 cell, Rot4 direction) =>
        WithRotation(tool, direction, () =>
        {
            tool.DesignateSingleCell(cell);
            return FindAt(map, cell, tool.PlacingDef.defName);
        });

    internal static TunnelConstruction Start(Map map, Designator_Build entranceTool, IntVec3 cell)
    {
        if (!cell.InBounds(map) || cell.Fogged(map)) return null;
        var exitTool = BuildCopyCommandUtility.FindAllowedDesignator(DefDatabase<ThingDef>.GetNamed(ExitDef));
        var beltTool = BuildCopyCommandUtility.FindAllowedDesignator(DefDatabase<ThingDef>.GetNamed(BeltDef));
        // Leave the ordinary single-cell build command available if the other
        // designators cannot be selected in this scenario.
        if (!Allowed(exitTool) || !Allowed(beltTool) || !Allowed(entranceTool)) return null;
        var existing = FindAt(map, cell, EntranceDef);
        bool reuse = existing != null;
        var entranceRotation = reuse ? existing.Rotation : PlacingRotation(entranceTool);
        var plan = new TunnelConstruction(map, cell, entranceRotation, entranceTool, exitTool, beltTool);
        if (!reuse)
        {
            var report = entranceTool.CanDesignateCell(cell);
            if (!report.Accepted) return null;
            entranceTool.DesignateSingleCell(cell);
            entranceTool.Finalize(true);
        }
        if (FindAt(map, cell, EntranceDef) == null) return null;
        Find.DesignatorManager.Select(exitTool);
        PlacingRotation(exitTool) = entranceRotation;
        return plan;
    }

    // Follow the entrance heading first, then make at most one right-angle
    // turn. The player can independently rotate the exit's surface output.
    internal bool Plan(IntVec3 destination)
    {
        sections.Clear();
        Rejection = null;
        var forward = facing.FacingCell;
        var difference = destination - entrance;
        int along = difference.x * forward.x + difference.z * forward.z;
        if (along <= 0 || !destination.InBounds(map) || destination.Fogged(map))
            return Reject("RFE_Tunnel_Forward".Translate());

        var corner = entrance + forward * along;
        var offset = destination - corner;
        Rot4 lateral = offset.x > 0 ? Rot4.East : offset.x < 0 ? Rot4.West :
            offset.z > 0 ? Rot4.North : Rot4.South;
        var cell = entrance + forward;
        while (cell != destination)
        {
            Rot4 direction = (cell - entrance).x * forward.x + (cell - entrance).z * forward.z < along
                ? facing : lateral;
            if (!cell.InBounds(map) || cell.Fogged(map))
                return Reject("RFE_Tunnel_Blocked".Translate());
            var existing = BeltConstruction.BeltAt(map, cell, (ThingDef)belt.PlacingDef);
            if (existing != null)
            {
                if (existing.Faction != Faction.OfPlayer || BeltConstruction.BeltDef(existing)?.defName != BeltDef ||
                    existing.Rotation != direction)
                    return Reject("RFE_Tunnel_Blocked".Translate());
            }
            else
            {
                var report = GenConstruct.CanPlaceBlueprintAt(belt.PlacingDef, cell, direction, map, instant);
                if (!report.Accepted) return Reject(report.Reason);
            }
            sections.Add((cell, direction, existing != null));
            cell += direction.FacingCell;
        }

        Rot4 approach = destination == corner ? facing : lateral;
        var existingExit = FindAt(map, destination, ExitDef);
        if ((existingExit?.Rotation ?? PlacingRotation(Exit)) == approach.Opposite)
            return Reject("RFE_Tunnel_ExitFacing".Translate());
        if (existingExit != null) return true;
        var exitReport = Exit.CanDesignateCell(destination);
        if (!exitReport.Accepted) return Reject(exitReport.Reason);
        return true;
    }

    private bool Reject(string reason)
    {
        Rejection = reason;
        return false;
    }

    internal bool Place(IntVec3 destination, List<Blueprint_Build> placed)
    {
        if (!Current || !Allowed(Exit) || !Allowed(belt) || !Plan(destination)) return false;
        placed.Clear();
        foreach (var section in sections)
        {
            if (section.Existing) continue;
            if (PlaceSection(belt, map, section.Cell, section.Direction) is Blueprint_Build blueprint) placed.Add(blueprint);
        }
        if (FindAt(map, destination, ExitDef) == null)
        {
            Exit.DesignateSingleCell(destination);
            if (FindAt(map, destination, ExitDef) is Blueprint_Build exitPlan) placed.Add(exitPlan);
        }
        Exit.Finalize(true);
        return true;
    }

    internal void Draw()
    {
        var destination = UI.MouseCell();
        bool valid = Plan(destination);
        BeltControls.DrawTunnelPreview(sections, destination, valid, Rejection);
    }
}
