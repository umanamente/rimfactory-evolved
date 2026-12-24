using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(SectionLayer_EdgeShadows), nameof(SectionLayer_EdgeShadows.Regenerate))]
internal static class MemorialEdges
{
    // Keep the normal edge shadow for every non-memorial SculptureLarge. The three
    // steles have their own defs and opt out of grid shadows directly in XML.
    private static bool CastsEdge(Thing item) =>
        item.def.castEdgeShadows && (item is not Building_Art || SpecialSculpture.For(item) == null);

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToArray();
        var def = AccessTools.Field(typeof(Thing), nameof(Thing.def));
        var cast = AccessTools.Field(typeof(ThingDef), nameof(ThingDef.castEdgeShadows));
        var filter = AccessTools.Method(typeof(MemorialEdges), nameof(CastsEdge));
        // The cell itself and its cardinal and diagonal neighbours must agree.
        for (int i = 1; i < code.Length; ++i)
        {
            if (!code[i - 1].LoadsField(def) || !code[i].LoadsField(cast)) continue;
            code[i - 1].opcode = OpCodes.Nop;
            code[i - 1].operand = null;
            code[i].opcode = OpCodes.Call;
            code[i].operand = filter;
        }
        return code;
    }
}
