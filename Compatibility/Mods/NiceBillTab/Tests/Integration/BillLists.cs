using System.Collections;
using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Factory
    {
        private Building_DynamicBillGiver learner, stranger;
        private Building_WorkTable stonecutter;

        // One assembler learns from the stonecutter through its database. Another of the same type stands alone.
        private void Learners()
        {
            stonecutter = Building<Building_WorkTable>("TableStonecutter", -22, -24);
            var database = Building<Building>("PRF_RecipeDatabase", -22, -21);
            learner = Building<Building_DynamicBillGiver>("PRF_TypeTwoAssembler_I", -22, -18);
            stranger = Building<Building_DynamicBillGiver>("PRF_TypeTwoAssembler_I", 20, -18);
            if (probe.loaded) return;
            var queue = (List<RecipeDef>)AccessTools.Property(database.GetType(), "QueuedRecipes").GetValue(database);
            queue.Add(DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksGranite"));
        }

        private void BillLists()
        {
            var list = AccessTools.Method("NiceBillTab.Utils:GetAvailableRecipes");
            string[] Shown(Building_WorkTable table) => ((IEnumerable)list.Invoke(null, [table])).Cast<object>()
                .Select(holder => ((RecipeDef)AccessTools.Field(holder.GetType(), "recipe").GetValue(holder)).defName).ToArray();
            var learned = Shown(learner);
            Check(learned.SequenceEqual(["Make_StoneBlocksGranite"]),
                $"Nice Bill Tab shows what the assembler learned: {string.Join(" ", learned)}");
            Check(Shown(stranger).Length == 0, "Nice Bill Tab shows nothing for an assembler without a database");
            var ordinary = Shown(stonecutter);
            var expectedList = stonecutter.def.AllRecipes.Where(r => r.AvailableNow && r.AvailableOnNow(stonecutter)).Select(r => r.defName);
            Check(ordinary.Distinct().ToHashSet().SetEquals(expectedList), $"Nice Bill Tab lists {ordinary.Length} recipes of a stonecutter");
            // Two menus offer to paste a copied bill.
            var recipes = AccessTools.PropertyGetter(typeof(ThingDef), nameof(ThingDef.AllRecipes));
            var left = AccessTools.GetDeclaredMethods(AccessTools.TypeByName("NiceBillTab.TabBillsDrawer"))
                .Where(m => PatchProcessor.GetCurrentInstructions(m).Any(i => i.Calls(recipes))).Select(m => m.Name).ToArray();
            Check(left.Length == 0, "Pasting a bill checks the recipes of the machine: " + string.Join(" ", left));
        }
    }
}
