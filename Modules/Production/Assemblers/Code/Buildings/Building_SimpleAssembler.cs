using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public class Building_SimpleAssembler : Building_ProgrammableAssembler
    {
        private Bill finishingStoneBatch;

        public override void ExposeData()
        {
            base.ExposeData();
            // Bill load IDs include the recipe name. Wait for the saved job reference to resolve.
            if (Scribe.mode != LoadSaveMode.PostLoadInit || def.defName != "PRF_StoneWorks") return;

            foreach (var bill in BillStack.Bills)
            {
                if (bill == CurrentBillReport?.Bill)
                    finishingStoneBatch = bill;
                else
                    UpgradeStoneBill(bill);
            }
        }

        protected override void Notify_BillEnded()
        {
            base.Notify_BillEnded();
            // A saved batch already holds three chunks and must yield all three sets of blocks.
            if (finishingStoneBatch == null) return;
            UpgradeStoneBill(finishingStoneBatch);
            finishingStoneBatch = null;
        }

        private static void UpgradeStoneBill(Bill bill)
        {
            string single = bill.recipe?.defName switch
            {
                "PRF_StoneBlocksAnyBulk" => "Make_StoneBlocksAny",
                "PRF_SandstoneBlocksBulk" => "Make_StoneBlocksSandstone",
                "PRF_GraniteBlocksBulk" => "Make_StoneBlocksGranite",
                "PRF_LimestoneBlocksBulk" => "Make_StoneBlocksLimestone",
                "PRF_SlateBlocksBulk" => "Make_StoneBlocksSlate",
                "PRF_MarbleBlocksBulk" => "Make_StoneBlocksMarble",
                _ => null
            };
            if (single != null) bill.recipe = DefDatabase<RecipeDef>.GetNamed(single);
        }

        protected override IEnumerable<RecipeDef> GetImportedRecipes()
        {
            var recipes = new HashSet<RecipeDef>();
            // Imports recipes from mod extension and recipes tag
            if ((AssemblerDefModExtension?.importRecipesFrom?.Count ?? 0) > 0)
            {
                foreach (var r in AssemblerDefModExtension.importRecipesFrom.SelectMany(t => t.AllRecipes))
                {
                    if (recipes.Contains(r) || !SatisfiesSkillRequirements(r)) continue;
                    recipes.Add(r);
                    yield return r;
                }
            }
        }
    }
}
