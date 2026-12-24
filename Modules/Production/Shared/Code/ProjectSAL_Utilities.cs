using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.SAL3.Tools;

internal static class ProjectSal_Utilities
{
    public static Thing CalculateDominantIngredient(RecipeDef recipeDef, List<Thing> ingredients)
    {
        List<Thing> candidates = null;
        if (ingredients != null)
        {
            foreach (var stack in ingredients)
            {
                if (stack?.def?.IsStuff != true || stack.stackCount <= 0) continue;
                if (recipeDef.productHasIngredientStuff) return stack;
                (candidates ??= []).Add(stack);
            }
        }

        // Some callers require a material even for recipes with no stuff inputs.
        return candidates == null
            ? ThingMaker.MakeThing(ThingDefOf.Steel)
            : candidates.RandomElementByWeight(stack => stack.stackCount);
    }
}
