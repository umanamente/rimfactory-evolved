using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    [HarmonyPatch(typeof(CompFoodPoisonable), "Notify_RecipeProduced")]
    class Patch_CompFoodPoisonable_Notify_RecipeProduced
    {
        public static bool Prefix(CompFoodPoisonable __instance, Pawn pawn)
        {
            var assembler = Building_ProgrammableAssembler.ProducingFor(pawn);
            if (assembler == null) return true;
            if (Rand.Chance(assembler.FoodPoisonChance))
            {
                __instance.SetPoisoned(FoodPoisonCause.FilthyKitchen);
            }
            return false;
        }
    }
}
