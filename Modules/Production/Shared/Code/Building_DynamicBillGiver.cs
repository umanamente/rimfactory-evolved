using ProjectRimFactory.Common;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public abstract class Building_DynamicBillGiver : PRF_BuildingBill
    {
        
        // TODO: This could be much more efficient if that base is even used
        public new virtual IEnumerable<IntVec3> IngredientStackCells => GetComp<CompPowerWorkSetting>()?.GetRangeCells().
            Where(c => c.InBounds(Map)) ?? GenAdj.CellsAdjacent8Way(this).Where(c => c.InBounds(Map));

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            RegisterRecipes();
        }
        
        public List<RecipeDef> Recipes = [];

        private void RegisterRecipes()
        {
            Recipes ??= [];

            // A reinstalled machine retains its list, including explicitly listed recipes.
            if (def.recipes is { Count: > 0 })
                Recipes.AddRange(Recipes.Count == 0 ? def.recipes : def.recipes.Except(Recipes));

            foreach (var recipe in GetImportedRecipes())
            {
                if (Recipes.Contains(recipe)) continue;
                Recipes.Add(recipe);
            }
        }

        public new bool CurrentlyUsableForBills() => false;
        
        protected virtual IEnumerable<RecipeDef> GetImportedRecipes()
        {
            return [];
        }
        
        public new bool UsableForBillsAfterFueling()
        {
            return false;
        }
    }
}
