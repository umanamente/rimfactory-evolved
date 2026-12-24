using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(OverlayDrawer), "RenderForbiddenOverlay")]
internal static class FermenterItemMarker
{
    // The forbidden cross normally sits below the item center, on the hatch of
    // the tank in front. Keep it on the visible part of the stack instead.
    private static float Offset(float original, Thing thing)
    {
        if (thing.def.category != ThingCategory.Item || thing.Map is not { } map) return original;
        var south = thing.Position + IntVec3.South;
        return south.InBounds(map) && south.GetEdifice(map) is Building_SimpleAssembler building
            && building.GetComp<CompFermenterDisplay>() != null ? -.1f : original;
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var offset = AccessTools.Field(typeof(OverlayDrawer), "SingleCellForbiddenOffset");
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (offset == null || !instruction.LoadsField(offset)) continue;
            yield return new CodeInstruction(OpCodes.Ldarg_1);
            yield return CodeInstruction.Call(typeof(FermenterItemMarker), nameof(Offset));
        }
    }
}
