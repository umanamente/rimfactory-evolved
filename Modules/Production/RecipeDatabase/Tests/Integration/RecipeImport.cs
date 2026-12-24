using System.Reflection;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void RecipeImport(bool assemblerFirst)
    {
        int x = assemblerFirst ? -16 : 6;
        var station = At(x, -10);
        var near = At(x + 3, -10);
        var far = At(x + 3, -20);
        Building_SmartAssembler assembler = null;
        if (assemblerFirst) assembler = (Building_SmartAssembler)Place("PRF_TypeOneAssembler_I", station);
        var database = (Building_RecipeHolder)Place("PRF_RecipeDatabase", near);
        assembler ??= (Building_SmartAssembler)Place("PRF_TypeOneAssembler_I", station);
        Place("TableStonecutter", At(x + 3, -13));
        var granite = DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksGranite");
        var marble = DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksMarble");
        var field = typeof(Building_RecipeHolder).GetField("recipeSubscribers", BindingFlags.NonPublic | BindingFlags.Instance);

        void Verify(string step, int subscriptions, params RecipeDef[] expected)
        {
            var listeners = (IEnumerable<IRecipeSubscriber>)field.GetValue(database);
            int count = listeners.Count(s => s == assembler);
            Check(count == subscriptions && assembler.Recipes.Count == expected.Length && expected.All(assembler.Recipes.Contains),
                $"Assembler first={assemblerFirst} {step} subscriptions={count} recipes={assembler.Recipes.Count}");
        }

        database.QueuedRecipes.Add(granite);
        Advance(2200);
        Verify("first recipe", 1, granite);
        assembler.RecipeProviderSpawnedAt(near, database);
        assembler.RecipeProviderSpawnedAt(near, database);
        Verify("repeated notifications", 1, granite);

        DebugSettings.unlimitedPower = false;
        database.GetComp<CompPowerTrader>().PowerOn = false;
        database.QueuedRecipes.Add(marble);
        Advance(2200);
        Check(database.Recipes.Count == 1, "Learning paused without power");
        Verify("power lost", 1, granite);
        DebugSettings.unlimitedPower = true;
        database.GetComp<CompPowerTrader>().PowerOn = true;
        assembler.GetComp<CompPowerTrader>().PowerOn = true;
        Advance(2200);
        Verify("second recipe", 1, granite, marble);

        database.DeSpawn();
        Verify("database removed", 0);
        GenSpawn.Spawn(database, far, map);
        Verify("database out of range", 0);
        database.DeSpawn();
        GenSpawn.Spawn(database, near, map);
        Verify("database returned", 1, granite, marble);
        assembler.DeSpawn();
        GenSpawn.Spawn(assembler, far, map);
        Verify("assembler out of range", 0);
        assembler.DeSpawn();
        GenSpawn.Spawn(assembler, station, map);
        Verify("assembler returned", 1, granite, marble);
    }
}
