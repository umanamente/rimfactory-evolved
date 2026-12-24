using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// RimWorld already transfers Rotation. Only an in-progress drag needs the
// replacement object, even when two belts share the same cell.
[StaticConstructorOnStartup]
internal sealed class CompBeltConstruction : CompConstructionSettings
{
    static CompBeltConstruction()
    {
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.blueprintDef == null || def.frameDef == null || !BeltConstruction.Supports(def)) continue;
            foreach (var site in new[] { def.blueprintDef, def.frameDef })
                site.comps = [.. site.comps, new CompProperties(typeof(CompBeltConstruction))];
        }
    }

    internal override void OnCreated(Thing next, Map map) =>
        map.GetComponent<BeltControls>().ContinueDrag(parent, next);
}

internal sealed class BeltConstruction
{
    private static readonly AccessTools.FieldRef<Designator_Place, Rot4> PlacingRotation =
        AccessTools.FieldRefAccess<Designator_Place, Rot4>("placingRot");

    internal static bool Supports(ThingDef def) => def?.thingClass == typeof(Building_BeltConveyor) &&
        def.placeWorkers?.Contains(typeof(PlaceWorker_Conveyor)) == true &&
        def.rotatable && def.size == IntVec2.One && !def.MadeFromStuff;

    internal static ThingDef BeltDef(Thing thing) => thing switch
    {
        Blueprint_Build or Frame => thing.def.entityDefToBuild as ThingDef,
        Building_BeltConveyor => thing.def,
        _ => null
    };

    private static bool SameLevel(ThingDef def, ThingDef other) =>
        other != null && typeof(Building_BeltConveyor).IsAssignableFrom(other.thingClass) &&
        (other.thingClass == typeof(Building_BeltConveyorUGConnector) ||
         (other.GetModExtension<ModExtension_Conveyor>()?.underground == true) ==
         (def.GetModExtension<ModExtension_Conveyor>()?.underground == true));

    internal static Thing BeltAt(Map map, IntVec3 cell, ThingDef def)
    {
        foreach (var thing in cell.GetThingList(map))
            if (SameLevel(def, BeltDef(thing))) return thing;
        return null;
    }

    internal static bool Turn(Thing thing, Rot4 facing)
    {
        var map = thing.Map;
        if (map == null || !(thing.Position + facing.FacingCell).InBounds(map)) return false;
        if (thing.Rotation == facing) return true;
        if (thing is Building_BeltConveyor belt) belt.TurnInPlace(facing);
        else
        {
            thing.Rotation = facing;
            map.mapDrawer.MapMeshDirty(thing.Position, MapMeshFlagDefOf.Things | MapMeshFlagDefOf.Buildings);
        }
        return true;
    }

    internal static Designator_Build Extension(Thing source, ThingDef def)
    {
        var cell = source.Position + source.Rotation.FacingCell;
        var map = source.Map;
        if (!cell.InBounds(map) || cell.Fogged(map) || BeltAt(map, cell, def) != null) return null;
        var tool = BuildCopyCommandUtility.FindAllowedDesignator(def);
        return tool is { Disabled: false } &&
            GenConstruct.CanPlaceBlueprintAt(def, cell, source.Rotation, map, DebugSettings.godMode)
            ? tool : null;
    }

    private readonly Map map;
    private readonly ThingDef def;
    private readonly Rot4 initial;
    private readonly Vector3 offset;
    private readonly bool instant;
    internal readonly Designator_Build Tool;
    internal Thing Source;
    internal readonly BeltStroke Path;
    internal readonly List<ThingDefCountClass> Costs;
    internal string Rejection { get; private set; }

    internal BeltConstruction(Map map, Designator_Build tool, Thing source)
    {
        this.map = map;
        Tool = tool;
        Source = source;
        def = (ThingDef)tool.PlacingDef;
        initial = source?.Rotation ?? PlacingRotation(tool);
        instant = DebugSettings.godMode;
        Costs = def.CostListAdjusted(tool.StuffDef);
        var mouse = UI.MouseMapPosition();
        BeltCell? origin = null;
        if (source != null)
        {
            origin = new BeltCell(source.Position.x, source.Position.z);
            var output = source.Position + initial.FacingCell;
            // At far zoom a usable handle can be larger than a whole cell.
            if (mouse.ToIntVec3() != output) offset = output.ToVector3Shifted() - mouse;
        }
        mouse += offset;
        Path = new BeltStroke(mouse.x, mouse.z, initial.AsInt, origin, Inspect);
    }

    internal bool Current
    {
        get
        {
            var manager = Find.DesignatorManager;
            if (instant != DebugSettings.godMode || map != Find.CurrentMap) return false;
            if (Source == null) return manager.SelectedDesignator == Tool && IsLine(manager);
            return manager.SelectedDesignator == null && Find.Selector.SingleSelectedThing == Source &&
                Source.Spawned && Source.Map == map && Source.Faction == Faction.OfPlayer &&
                Source.Rotation == initial && Source.Position + initial.FacingCell == Position(0);
        }
    }

    internal static bool IsLine(DesignatorManager manager) => manager.SelectedStyle?.defName == "Line";
    internal static IntVec3 Position(BeltCell c) => new(c.X, 0, c.Z);
    internal IntVec3 Position(int i) => Position(Path[i]);

    internal void Sample()
    {
        var p = UI.MouseMapPosition() + offset;
        Path.Move(p.x, p.z);
    }

    private BeltSpace Inspect(BeltCell cell, int direction)
    {
        var pos = Position(cell);
        if (!pos.InBounds(map) || pos.Fogged(map)) return BeltSpace.Blocked;
        if (BeltAt(map, pos, def) != null) return BeltSpace.OccupiedBelt;
        var report = GenConstruct.CanPlaceBlueprintAt(def, pos, new Rot4(direction), map, instant);
        if (report.Accepted) return BeltSpace.Free;
        Rejection = report.Reason;
        return BeltSpace.Blocked;
    }

    internal bool CanStart() => Inspect(Path[0], initial.AsInt) == BeltSpace.Free;

    // Recheck the whole path, including the final direction of each corner,
    // before asking the game's construction tool to place the first blueprint.
    internal bool Place(List<Blueprint_Build> placed)
    {
        if (Path.Blocked.HasValue || !Current || !Tool.Visible || Tool.Disabled ||
            !Verse.Current.Game.Rules.DesignatorAllowed(Tool) || TutorSystem.TutorialMode) return false;
        if (Path.End is { } end && Inspect(end, 0) != BeltSpace.OccupiedBelt) return false;
        var original = PlacingRotation(Tool);
        try
        {
            for (int i = 0; i < Path.Count; i++)
            {
                var cell = Position(i);
                if (!cell.InBounds(map) || cell.Fogged(map) || BeltAt(map, cell, def) != null) return false;
                PlacingRotation(Tool) = new Rot4(Path.Direction(i));
                var report = Tool.CanDesignateCell(cell);
                if (!report.Accepted)
                {
                    Rejection = report.Reason;
                    return false;
                }
            }
            placed.Clear();
            for (int i = 0; i < Path.Count; i++)
            {
                var cell = Position(i);
                PlacingRotation(Tool) = new Rot4(Path.Direction(i));
                Tool.DesignateSingleCell(cell);
                if (BeltAt(map, cell, def) is Blueprint_Build plan && plan.def.entityDefToBuild == def)
                    placed.Add(plan);
            }
            Tool.Finalize(true);
            return true;
        }
        finally
        {
            PlacingRotation(Tool) = original;
        }
    }
}
