using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void RecipeProducts()
    {
        var table = (Building_WorkTable)Place("TableStonecutter", At(-18, -20));
        var sal = (IRecipeProductWorker)Place("PRF_AutoCrafter", table.InteractionCell);
        var worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        var chunk = ThingMaker.MakeThing(ThingDef.Named("ChunkGranite"));
        var recipe = DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksAny");
        var original = table.def.modExtensions;
        var bonus = new ModExtension_ModifyProduct { def = ThingDefOf.Steel, count = 7 };
        Thing[] Run() => GenRecipe.MakeRecipeProducts(recipe, worker, [chunk], chunk, table).ToArray();
        try
        {
            table.def.modExtensions = [bonus];
            var pair = Run();
            Check(pair.Length == 2 && pair[0].stackCount == 20 && pair[1].def == ThingDefOf.Steel &&
                pair[1].stackCount == 7, "Core appends the bonus exactly once");
            bonus.replaceOrigProduct = true;
            Check(Run().Single().def == ThingDefOf.Steel, "Replacement removes the original output");
            bonus.autoModify = false;
            Check(Run().Single().def.defName == "BlocksGranite", "Disabled bonus leaves the recipe unchanged");
        }
        finally
        {
            table.def.modExtensions = original;
        }

        // Exercise the pawnless production path without installing a test recipe into the bill UI.
        var make = typeof(IRecipeProductWorker).Assembly.GetType("ProjectRimFactory.AutoMachineTool.GenRecipe2", true)
            .GetMethod("MakeRecipeProducts");
        var wood = ThingMaker.MakeThing(ThingDefOf.WoodLog);
        var rice = ThingMaker.MakeThing(ThingDef.Named("RawRice"));
        var order = new RecipeDef
        {
            workSkill = SkillDefOf.Construction,
            products = [new ThingDefCountClass(ThingDef.Named("Bed"), 1),
                new ThingDefCountClass(ThingDef.Named("MealSimple"), 3)]
        };
        var output = ((IEnumerable<Thing>)make.Invoke(null,
            [order, sal, new List<Thing> { wood, rice }, wood, table, null])).ToList();
        Check(output.Count == 2 && output[0] is MinifiedThing package &&
            package.InnerThing.Stuff == wood.def && package.InnerThing.TryGetQuality(out _),
            "S.A.L. wraps furniture with the input material and quality");
        Check(output[1].stackCount == 3 && output[1].TryGetComp<CompIngredients>().ingredients.Contains(rice.def),
            "S.A.L. keeps product counts and ingredient history");
    }
}
