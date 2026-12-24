using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    public interface IRecipeProductWorker
    {
        Map Map { get; }
        IntVec3 Position { get; }
        Room GetRoom(RegionType type);
        int GetSkillLevel(SkillDef skillDef);
    }

    public static class IRecipeProductWorkerExtension
    {
        public static float GetStatValue(this IRecipeProductWorker maker, StatDef stat, bool applyPostProcess = true)
        {
            if (stat == StatDefOf.FoodPoisonChance)
            {
                return 0.0005f;
            }
            return 1.0f;
        }
    }

    // S.A.L. carries a skill profile and a position, but has no crafting pawn or job.
    static class GenRecipe2
    {
        public static IEnumerable<Thing> MakeRecipeProducts(RecipeDef recipeDef, IRecipeProductWorker worker,
            List<Thing> ingredients, Thing dominantIngredient, IBillGiver billGiver, Precept_ThingStyle precept = null)
        {
            var yieldFactor = recipeDef.efficiencyStat is { } stat ? worker.GetStatValue(stat) : 1f;
            if (billGiver is Building_WorkTable bench && recipeDef.workTableEfficiencyStat is { } tableStat)
                yieldFactor *= bench.GetStatValue(tableStat);

            if (recipeDef.products is { } outputs)
            {
                foreach (var output in outputs)
                {
                    var item = CreateItem(output, yieldFactor, dominantIngredient, ingredients);
                    if (item.TryGetComp<CompFoodPoisonable>() is { } food)
                        CheckKitchen(food, worker);
                    yield return Finish(item, worker, recipeDef, precept);
                }
            }

            if (recipeDef.specialProducts == null) yield break;
            foreach (var operation in recipeDef.specialProducts)
            foreach (var input in ingredients)
            {
                var batch = operation switch
                {
                    SpecialProductType.StoneBlocks => input.StoneBlockProducts(null, yieldFactor),
                    SpecialProductType.Smelted => input.SmeltProducts(yieldFactor),
                    SpecialProductType.Butchery when input is Corpse body => ButcherProducts(body, yieldFactor, worker),
                    SpecialProductType.Butchery => input.ButcherProducts(null, yieldFactor),
                    _ => throw new System.NotSupportedException($"Unknown special product {operation}")
                };
                foreach (var output in batch) yield return Finish(output, worker, recipeDef, precept);
            }
        }

        private static Thing CreateItem(ThingDefCountClass output, float factor, Thing dominant, List<Thing> inputs)
        {
            var material = output.thingDef.MadeFromStuff ? dominant.def : null;
            var item = ThingMaker.MakeThing(output.thingDef, material);
            item.stackCount = Mathf.CeilToInt(factor * output.count);
            if (dominant != null) item.SetColor(dominant.DrawColor, false);
            if (item.TryGetComp<CompIngredients>() is { } history)
                foreach (var input in inputs) history.RegisterIngredient(input.def);
            return item;
        }

        private static void CheckKitchen(CompFoodPoisonable food, IRecipeProductWorker worker)
        {
            var kitchen = RoomStatDefOf.FoodPoisonChance;
            float risk = worker.GetRoom(RegionType.Set_Passable)?.GetStat(kitchen) ?? kitchen.roomlessScore;
            // The cook roll is conditional. An extra roll here changes the map's random stream.
            if (Rand.Chance(risk))
                food.SetPoisoned(FoodPoisonCause.FilthyKitchen);
            else if (Rand.Chance(worker.GetStatValue(StatDefOf.FoodPoisonChance)))
                food.SetPoisoned(FoodPoisonCause.IncompetentCook);
        }

        private static Thing Finish(Thing item, IRecipeProductWorker worker, RecipeDef recipe, Precept_ThingStyle style)
        {
            if (item.TryGetComp<CompQuality>() is { } quality)
            {
                if (recipe.workSkill == null)
                    Log.Error($"S.A.L. needs a work skill to assign quality for {recipe.defName}.");
                int skill = worker.GetSkillLevel(recipe.workSkill);
                quality.SetQuality(QualityUtility.GenerateQualityCreatedByPawn(skill, false), ArtGenerationContext.Colony);
            }
            if (style != null) item.StyleSourcePrecept = style;
            return item.def.Minifiable ? item.MakeMinified() : item;
        }

        internal static bool SupportsSpecialProducts(RecipeDef recipe) =>
            recipe.specialProducts == null || recipe.specialProducts.TrueForAll(type =>
                type is SpecialProductType.Butchery or SpecialProductType.Smelted or SpecialProductType.StoneBlocks);

        public static IEnumerable<Thing> ButcherProducts(Corpse corpse, float efficiency, IRecipeProductWorker worker)
        {
            var animal = corpse.InnerPawn;
            foreach (var cut in animal.ButcherProducts(null, efficiency)) yield return cut;
            if (animal.RaceProps.BloodDef is { } blood)
                FilthMaker.TryMakeFilth(worker.Position, worker.Map, blood, animal.LabelIndefinite(), 1);
        }
    }
}
