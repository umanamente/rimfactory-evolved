using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(JobGiver_Work), "PawnCanUseWorkGiver")]
public class Patch_JobGiver_Work_PawnCanUseWorkGiver
{
    // Keep a lower-priority giver from claiming the drone while the current grower still has cells to search.
    private static bool Prefix(Pawn pawn, ref bool __result)
    {
        if (DroneGrowerAttempt.For(pawn)?.PausedAt == null) return true;
        __result = false;
        return false;
    }

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var colonySubhuman = AccessTools.PropertyGetter(typeof(Pawn), nameof(Pawn.IsColonySubhuman));
        var mechRestriction = AccessTools.Field(typeof(WorkGiverDef), nameof(WorkGiverDef.canBeDoneByMechs));
        foreach (var instruction in instructions)
        {
            // Drones can use the player station's work settings even though they are not colonists.
            if (instruction.Calls(colonySubhuman))
            {
                yield return CodeInstruction.Call(typeof(Patch_JobGiver_Work_PawnCanUseWorkGiver), nameof(IsColonySubhumanOrDrone))
                    .MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                continue;
            }

            // Preserve vanilla mech eligibility. Only the ordinary strip job has a drone-specific exemption.
            if (instruction.LoadsField(mechRestriction))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_1).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                yield return CodeInstruction.Call(typeof(Patch_JobGiver_Work_PawnCanUseWorkGiver), nameof(CanBeDoneByMechs));
                continue;
            }

            yield return instruction;
        }
    }

    private static bool IsColonySubhumanOrDrone(Pawn pawn) => pawn is Pawn_Drone || pawn.IsColonySubhuman;

    private static bool CanBeDoneByMechs(WorkGiverDef work, Pawn pawn)
    {
        return work.canBeDoneByMechs || pawn is Pawn_Drone && work.giverClass == typeof(WorkGiver_Strip);
    }
}
