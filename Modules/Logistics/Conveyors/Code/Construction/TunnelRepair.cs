using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.AutoMachineTool;

// The existing connectors fix the route's endpoints. Only the ordinary
// underground sections between them may be added or rotated.
internal sealed class TunnelRepair(Map map, Rot4 direction)
{
    private readonly List<IntVec3> missing = [];
    private readonly List<(Thing Thing, Rot4 Direction)> turns = [];

    internal static Gizmo CommandFor(Building_BeltConveyorUGConnector source)
    {
        if (!source.Spawned || source.Faction != Faction.OfPlayer || !source.Disconnected ||
            Find.Selector.SingleSelectedThing != source) return null;

        var targetDef = DefDatabase<ThingDef>.GetNamed(source.ToUnderground
            ? TunnelConstruction.ExitDef : TunnelConstruction.EntranceDef);
        var targets = new List<Building_BeltConveyorUGConnector>();
        foreach (var thing in source.Map.listerThings.ThingsOfDef(targetDef))
            if (thing is Building_BeltConveyorUGConnector target && Plan(source, target) != null)
                targets.Add(target);
        if (targets.Count == 0) return null;
        targets.Sort((a, b) => Distance(source, a).CompareTo(Distance(source, b)));

        return new Command_Action
        {
            defaultLabel = "RFE_Tunnel_Connect".Translate(),
            defaultDesc = "RFE_Tunnel_ConnectDesc".Translate(),
            icon = TransitDisplay.OverlayIcon,
            groupable = false,
            action = () =>
            {
                if (targets.Count == 1)
                {
                    Connect(source, targets[0]);
                    return;
                }
                var choices = new List<FloatMenuOption>();
                foreach (var target in targets)
                {
                    string label = target.LabelCap + " (" + target.Position.x + ", " + target.Position.z + ")";
                    choices.Add(new FloatMenuOption(label, () => Connect(source, target)));
                }
                Find.WindowStack.Add(new FloatMenu(choices));
            }
        };
    }

    private static int Distance(Thing source, Thing target) =>
        (source.Position - target.Position).LengthManhattan;

    private static TunnelRepair Plan(Building_BeltConveyorUGConnector source, Building_BeltConveyorUGConnector target)
    {
        if (!source.Spawned || !target.Spawned || source.Map != target.Map ||
            source.Faction != Faction.OfPlayer || target.Faction != Faction.OfPlayer ||
            source.ToUnderground == target.ToUnderground || !source.Disconnected || !target.Disconnected)
            return null;

        var entrance = source.ToUnderground ? source : target;
        var exit = source.ToUnderground ? target : source;
        var delta = exit.Position - entrance.Position;
        if (delta.x != 0 && delta.z != 0 || delta == IntVec3.Zero) return null;
        var direction = delta.x > 0 ? Rot4.East : delta.x < 0 ? Rot4.West :
            delta.z > 0 ? Rot4.North : Rot4.South;
        var map = source.Map;
        var plan = new TunnelRepair(map, direction);
        var beltDef = DefDatabase<ThingDef>.GetNamed(TunnelConstruction.BeltDef);
        var step = direction.FacingCell;
        for (var cell = entrance.Position + step; cell != exit.Position; cell += step)
        {
            if (cell.Fogged(map)) return null;
            var existing = BeltConstruction.BeltAt(map, cell, beltDef);
            if (existing == null) plan.missing.Add(cell);
            else if (existing.Faction != Faction.OfPlayer || BeltConstruction.BeltDef(existing) != beltDef)
                return null;
            else if (existing.Rotation != direction) plan.turns.Add((existing, direction));
        }
        if (entrance.Rotation != direction) plan.turns.Add((entrance, direction));
        if (exit.Rotation == direction.Opposite)
        {
            // Preserve a valid surface output heading; an exit at the map
            // edge can use a side output if extending straight is impossible.
            Rot4 exitDirection = direction;
            if (!(exit.Position + exitDirection.FacingCell).InBounds(map))
                exitDirection = direction.RotateAsNew(RotationDirection.Clockwise);
            if (!(exit.Position + exitDirection.FacingCell).InBounds(map))
                exitDirection = direction.RotateAsNew(RotationDirection.Counterclockwise);
            if (!(exit.Position + exitDirection.FacingCell).InBounds(map)) return null;
            plan.turns.Add((exit, exitDirection));
        }
        // A route already fully planned with correct headings needs only
        // construction; do not offer another command that does nothing.
        return plan.missing.Count == 0 && plan.turns.Count == 0 ? null : plan;
    }

    private static void Connect(Building_BeltConveyorUGConnector source, Building_BeltConveyorUGConnector target)
    {
        var plan = Plan(source, target);
        if (plan == null || source.Map != Find.CurrentMap)
        {
            Reject();
            return;
        }
        plan.Place();
    }

    private void Place()
    {
        Designator_Build tool = null;
        if (missing.Count != 0)
        {
            var beltDef = DefDatabase<ThingDef>.GetNamed(TunnelConstruction.BeltDef);
            tool = BuildCopyCommandUtility.FindAllowedDesignator(beltDef);
            if (!TunnelConstruction.Allowed(tool))
            {
                Reject();
                return;
            }
            foreach (var cell in missing)
            {
                var report = GenConstruct.CanPlaceBlueprintAt(beltDef, cell, direction, map, DebugSettings.godMode);
                if (report.Accepted) continue;
                Reject(report.Reason);
                return;
            }
        }

        // Validate the entire line before changing any heading or placing the
        // first blueprint. If placement fails, cancel only newly added work.
        var added = new List<Thing>();
        foreach (var cell in missing)
        {
            var section = TunnelConstruction.PlaceSection(tool, map, cell, direction);
            if (section == null)
            {
                foreach (var thing in added)
                    thing.Destroy(thing is Blueprint_Build ? DestroyMode.Cancel : DestroyMode.Vanish);
                Reject();
                return;
            }
            added.Add(section);
        }
        foreach (var turn in turns)
            BeltConstruction.Turn(turn.Thing, turn.Direction);
        if (tool != null) tool.Finalize(true);
        else SoundDefOf.DragSlider.PlayOneShotOnCamera();
    }

    private static void Reject(string reason = null) =>
        Messages.Message(reason.NullOrEmpty() ? "RFE_Tunnel_Blocked".Translate() : reason,
            MessageTypeDefOf.RejectInput, historical: false);
}
