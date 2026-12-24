using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

internal abstract class CompConstructionSettings : ThingComp
{
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        if (!respawningAfterLoad) ConstructionTransition.Created(parent, parent.Map);
    }

    internal abstract void OnCreated(Thing next, Map map);
    internal virtual void OnReplaced(Thing next, Map map) { }
}

// Only accept a successor spawned by this exact construction operation.
// Keep the outer operation intact if another mod starts a nested one.
[HarmonyPatch]
internal static class ConstructionTransition
{
    private sealed class Transition(CompConstructionSettings settings)
    {
        internal readonly CompConstructionSettings Settings = settings;
        internal readonly Map Map = settings.parent.Map;
        internal Thing Next;
    }

    [ThreadStatic] private static Transition current;
    internal static bool Replacing(Thing thing) => current?.Settings.parent == thing;

    internal static ThingDef Definition(Thing thing) =>
        thing is Blueprint_Build or Frame ? thing.def.entityDefToBuild as ThingDef : thing?.def;

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Blueprint), nameof(Blueprint.TryReplaceWithSolidThing));
        yield return AccessTools.Method(typeof(Frame), nameof(Frame.FailConstruction));
        yield return AccessTools.Method(typeof(Frame), nameof(Frame.CompleteConstruction));
    }

    private static void Prefix(Thing __instance, out Transition __state)
    {
        __state = current;
        current = __instance.TryGetComp<CompConstructionSettings>() is { } settings ? new Transition(settings) : null;
    }

    internal static void Created(Thing next, Map map)
    {
        if (current is not { Next: null } step || step.Map != map ||
            next.Position != step.Settings.parent.Position || Definition(next) != Definition(step.Settings.parent)) return;
        step.Next = next;
        step.Settings.OnCreated(next, map);
    }

    private static void Postfix()
    {
        if (current is { } step && step.Settings.parent.Destroyed)
            step.Settings.OnReplaced(step.Next, step.Map);
    }

    private static void Finalizer(Transition __state) => current = __state;
}
