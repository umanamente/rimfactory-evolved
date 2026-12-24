using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

[StaticConstructorOnStartup]
internal sealed class CompSplitterConstruction : CompConstructionSettings
{
    static CompSplitterConstruction()
    {
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.blueprintDef == null || def.frameDef == null ||
                !typeof(Building_BeltSplitter).IsAssignableFrom(def.thingClass)) continue;
            foreach (var site in new[] { def.blueprintDef, def.frameDef })
                site.comps = [.. site.comps, new CompProperties(typeof(CompSplitterConstruction))];
        }
    }

    private SplitterTarget target;
    internal SplitterTarget Target => target ??= new SplitterTarget(parent);
    internal Dictionary<Rot4, Building_BeltSplitter.OutputLink> Outputs = new();

    public override void PostExposeData()
    {
        Scribe_Collections.Look(ref Outputs, "rfeSplitterOutputs", LookMode.Value, LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Outputs ??= new();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Spawned && parent.Faction == Faction.OfPlayer)
            yield return new SplitterRouteCommand(Target);
    }

    internal override void OnCreated(Thing next, Map map)
    {
        if (next is Building_BeltSplitter splitter)
        {
            // Once edited, every other exit stays closed until explicitly opened.
            if (Outputs.Count > 0)
                for (int d = 0; d < 4; d++) Target.EnsureOutputLink(new Rot4(d));
            foreach (var (direction, output) in Outputs) splitter.OutputLinks[direction] = output;
        }
        else if (next.TryGetComp<CompSplitterConstruction>() is { } site)
        {
            site.Outputs = Outputs;
            site.target = Target;
        }
        foreach (var (direction, output) in Outputs) output.Rebind(next, direction);
        Target.Owner = next;
    }
}

// Keep the editor attached to the same construction order as its thing changes.
internal sealed class SplitterTarget(Thing owner)
{
    internal Thing Owner = owner;
    internal ThingDef Definition => ConstructionTransition.Definition(Owner);
    internal bool IsUnderground => Definition.GetModExtension<ModExtension_Conveyor>()?.underground == true;
    internal IntVec3 Position => Owner.Position;
    internal TaggedString LabelCap => Owner.LabelCap;
    internal ThingDef def => Definition;
    internal Map Map => Owner.Map;
    internal Dictionary<Rot4, Building_BeltSplitter.OutputLink> OutputLinks =>
        Owner is Building_BeltSplitter splitter ? splitter.OutputLinks : Owner.TryGetComp<CompSplitterConstruction>().Outputs;

    internal static SplitterTarget For(Thing thing) => thing switch
    {
        Building_BeltSplitter => new SplitterTarget(thing),
        Blueprint_Build or Frame => thing.TryGetComp<CompSplitterConstruction>()?.Target,
        _ => null
    };

    internal Building_BeltSplitter.OutputLink EnsureOutputLink(Rot4 direction)
    {
        if (Owner is Building_BeltSplitter splitter) return splitter.EnsureOutputLink(direction);
        if (!OutputLinks.TryGetValue(direction, out var output))
        {
            output = new Building_BeltSplitter.OutputLink(Owner, direction);
            OutputLinks.Add(direction, output);
        }
        return output;
    }

    internal void AddOutgoingLink(Rot4 direction) => EnsureOutputLink(direction).Active = true;

    internal bool InputAt(Rot4 direction)
    {
        var cell = Position + direction.FacingCell;
        if (!cell.InBounds(Map)) return false;
        if (Owner is Building_BeltSplitter splitter)
            return splitter.IncomingLinks.Any(link => link.Position == cell &&
                Building_BeltSplitter.IsInputtingIntoThis(link, direction));
        return cell.GetThingList(Map).Any(t => SameLevel(t) && (For(t) is { } other
            ? other.OutputLinks.TryGetValue(direction.Opposite, out var output) && output.Active
            : t.Rotation.Opposite == direction));
    }

    internal bool SameLevel(Thing other)
    {
        var def = ConstructionTransition.Definition(other);
        return def != null && typeof(Building_BeltConveyor).IsAssignableFrom(def.thingClass) &&
            (def.GetModExtension<ModExtension_Conveyor>()?.underground == true) == IsUnderground;
    }
}

// The game selects the next frame/building, but drops selection on a failed build.
[HarmonyPatch(typeof(Frame), nameof(Frame.FailConstruction))]
internal static class SplitterRetrySelection
{
    private static void Prefix(Frame __instance, out bool __state) =>
        __state = __instance.TryGetComp<CompSplitterConstruction>() != null && Find.Selector.IsSelected(__instance);

    private static void Postfix(Frame __instance, bool __state)
    {
        if (__state && __instance.TryGetComp<CompSplitterConstruction>()?.Target.Owner is { Spawned: true } next &&
            next != __instance && next.Map == Find.CurrentMap)
            Find.Selector.Select(next, false, false);
    }
}
