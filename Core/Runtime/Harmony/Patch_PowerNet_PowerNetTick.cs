using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>
/// In every tick the game lists all consumers that wait for power, and asks each of them whether it is switched on and works.
/// From seven waiting consumers on, it uses the list only in every 30th tick. In the other ticks the search can stop at the seventh.
/// The choice of the game stays the same, so a colony with thousands of unpowered belts only loses the wasted work.
/// </summary>
[HarmonyPatch(typeof(PowerNet), nameof(PowerNet.PowerNetTick))]
[HarmonyPriority(Priority.Last)]
internal static class Patch_PowerNet_PowerNetTick
{
    // The game waits 200 / count ticks between two restarts, but at least 30.
    private const int LongestWait = 200, ShortestWait = 30, Enough = LongestWait / ShortestWait + 1;

    private static bool CanStop(List<CompPowerTrader> waiting) =>
        waiting.Count == Enough && Find.TickManager.TicksGame % ShortestWait != 0;

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var code = instructions.ToList();
        var waiting = AccessTools.Field(typeof(PowerNet), "partsWantingPowerOn");
        var add = AccessTools.Method(typeof(List<CompPowerTrader>), nameof(List<CompPowerTrader>.Add));
        int added = code.FindIndex(c => c.Calls(add));
        int loop = added < 0 ? -1 : code.FindIndex(added, c => c.opcode == OpCodes.Blt || c.opcode == OpCodes.Blt_S);
        // Run after other mods and check the numbers, so a changed rule leaves the method as it is.
        if (waiting == null || loop < 0 || !code.Take(added).Any(c => c.LoadsField(waiting)) ||
            code.Skip(loop).Count(c => c.LoadsConstant(LongestWait)) != 1 || code.Skip(loop).Count(c => c.LoadsConstant(ShortestWait)) != 2)
        {
            Log.Warning("[RimFactory Evolved] The restart of machines after a power failure works differently here. Its search is not shortened.");
            return code;
        }

        var end = generator.DefineLabel();
        code[loop + 1].labels.Add(end);
        code.InsertRange(added + 1,
        [
            new CodeInstruction(OpCodes.Ldsfld, waiting),
            CodeInstruction.Call(typeof(Patch_PowerNet_PowerNetTick), nameof(CanStop)),
            new CodeInstruction(OpCodes.Brtrue, end)
        ]);
        return code;
    }
}
