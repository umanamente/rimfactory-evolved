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
        // Outside the wall the line continues with the belt that leads into it.
        if (def.defName == WallDef) def = FeedingBelt(source);
        var tool = BuildCopyCommandUtility.FindAllowedDesignator(def);
        if (tool is not { Disabled: false }) return null;
        return Fits(def, map, cell, source.Rotation) ||
            CrossesObstacles(def) && PartTool(WallDef) is { } wall && Fits(wall.PlacingDef, map, cell, source.Rotation)
            ? tool : null;
    }

    private const string WallDef = "PRF_Conveyor_Wall_I", FirstBeltDef = "PRF_Conveyor_Simple_I";

    // Wall and underground belts chosen by the player stay what they are.
    private static bool CrossesObstacles(ThingDef def) => def.defName != WallDef &&
        def.GetModExtension<ModExtension_Conveyor>()?.underground != true;

    private static Designator_Build PartTool(string defName)
    {
        var tool = BuildCopyCommandUtility.FindAllowedDesignator(DefDatabase<ThingDef>.GetNamed(defName));
        return TunnelConstruction.Allowed(tool) ? tool : null;
    }

    private static bool Fits(BuildableDef def, Map map, IntVec3 cell, Rot4 direction) =>
        GenConstruct.CanPlaceBlueprintAt(def, cell, direction, map, DebugSettings.godMode).Accepted;

    private static ThingDef FeedingBelt(Thing source)
    {
        var map = source.Map;
        var visited = new HashSet<Thing>();
        for (var belt = source; belt != null && visited.Add(belt);)
        {
            var def = BeltDef(belt);
            if (def.defName != WallDef)
            {
                if (Supports(def)) return def;
                break;
            }
            Thing feeder = null;
            for (int i = 0; i < 4 && feeder == null; i++)
            {
                var side = new Rot4(i);
                var cell = belt.Position + side.FacingCell;
                if (side != belt.Rotation && cell.InBounds(map) && BeltAt(map, cell, def) is { } next &&
                    next.Faction == Faction.OfPlayer && next.Rotation == side.Opposite) feeder = next;
            }
            belt = feeder;
        }
        return DefDatabase<ThingDef>.GetNamed(FirstBeltDef);
    }

    private readonly Map map;
    private readonly ThingDef def;
    private readonly Rot4 initial;
    private readonly Vector3 offset;
    private readonly bool instant;
    internal readonly Designator_Build Tool;
    internal Thing Source;
    internal readonly BeltStroke Path;
    private readonly Designator_Build wall, entrance, tunnel, exit;
    internal string Rejection { get; private set; }

    internal BeltConstruction(Map map, Designator_Build tool, Thing source)
    {
        this.map = map;
        Tool = tool;
        Source = source;
        def = (ThingDef)tool.PlacingDef;
        initial = source?.Rotation ?? PlacingRotation(tool);
        instant = DebugSettings.godMode;
        if (CrossesObstacles(def))
        {
            wall = PartTool(WallDef);
            entrance = PartTool(TunnelConstruction.EntranceDef);
            tunnel = PartTool(TunnelConstruction.BeltDef);
            exit = PartTool(TunnelConstruction.ExitDef);
            if (entrance == null || tunnel == null || exit == null) entrance = tunnel = exit = null;
        }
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

    internal Texture2D Icon(BeltPart part) => ToolFor(part).PlacingDef.uiIcon;

    private Designator_Build ToolFor(BeltPart part) => part switch
    {
        BeltPart.Wall => wall,
        BeltPart.Entrance => entrance,
        BeltPart.Tunnel => tunnel,
        BeltPart.Exit => exit,
        _ => Tool
    };

    internal string CostText()
    {
        var total = new Dictionary<ThingDef, int>();
        for (int i = 0; i < Path.Count; i++)
        {
            var tool = ToolFor(Path.Part(i));
            foreach (var cost in tool.PlacingDef.CostListAdjusted(tool.StuffDef))
                total[cost.thingDef] = total.TryGetValue(cost.thingDef, out int count) ? count + cost.count : cost.count;
        }
        string text = "";
        foreach (var (thing, count) in total) text += "   " + thing.LabelCap + " ×" + count;
        return text;
    }

    private BeltSpace Inspect(BeltCell cell, int direction)
    {
        var pos = Position(cell);
        if (!pos.InBounds(map) || pos.Fogged(map)) return BeltSpace.Blocked;
        var facing = new Rot4(direction);
        var space = BeltSpace.Blocked;
        if (BeltAt(map, pos, def) != null) space = BeltSpace.OccupiedBelt;
        else
        {
            var report = GenConstruct.CanPlaceBlueprintAt(def, pos, facing, map, instant);
            if (report.Accepted) space = BeltSpace.Free;
            else
            {
                Rejection = report.Reason;
                if (wall != null && Fits(wall.PlacingDef, map, pos, facing)) space = BeltSpace.Wall;
            }
        }
        if (tunnel == null || BeltAt(map, pos, (ThingDef)tunnel.PlacingDef) != null) return space;
        if (Fits(tunnel.PlacingDef, map, pos, facing)) space |= BeltSpace.Tunnel;
        if ((space & BeltSpace.Free) != 0 && Fits(entrance.PlacingDef, map, pos, facing) &&
            Fits(exit.PlacingDef, map, pos, facing)) space |= BeltSpace.Connector;
        return space;
    }

    internal bool CanStart() => Path.Count > 0;

    // Recheck the whole path, including the final direction of each corner,
    // before asking the game's construction tool to place the first blueprint.
    // A tunnel without an exit is left out, together with everything after it.
    // If the pointer ran into something impassable, the line up to it is still placed.
    internal bool Place(List<Blueprint_Build> placed)
    {
        if (Path.Count == 0 || !Current || !Tool.Visible || Tool.Disabled ||
            !Verse.Current.Game.Rules.DesignatorAllowed(Tool) || TutorSystem.TutorialMode) return false;
        if (Path.End is { } end && (Inspect(end, 0) & BeltSpace.OccupiedBelt) == 0) return false;
        for (int i = 0; i < Path.Count; i++)
        {
            var cell = Position(i);
            var tool = ToolFor(Path.Part(i));
            if (!cell.InBounds(map) || cell.Fogged(map) || BeltAt(map, cell, (ThingDef)tool.PlacingDef) != null) return false;
            var report = TunnelConstruction.WithRotation(tool, new Rot4(Path.Direction(i)), () => tool.CanDesignateCell(cell));
            if (report.Accepted) continue;
            Rejection = report.Reason;
            return false;
        }
        placed.Clear();
        for (int i = 0; i < Path.Count; i++)
            if (TunnelConstruction.PlaceSection(ToolFor(Path.Part(i)), map, Position(i), new Rot4(Path.Direction(i)))
                is Blueprint_Build plan) placed.Add(plan);
        Tool.Finalize(true);
        return true;
    }
}
