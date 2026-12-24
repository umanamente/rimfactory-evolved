using System.Security.Cryptography;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Requires the official Sushi package and its dependencies in a disposable quick-test profile.
public sealed class SushiRecipes : GameComponent
{
    private static readonly string[] Sushi =
    [
        "VCE_CookSushi_Simple", "VCE_CookSushi_Simple_Bulk",
        "VCE_CookSushi_Fine", "VCE_CookSushi_Fine_Bulk",
        "VCE_CookSushi_Lavish", "VCE_CookSushi_Lavish_Bulk", "VCE_CookSushi_Gourmet"
    ];
    private const string Surimi = "VCE_MakeHumanSurimi";
    private bool pending;
    private readonly List<string> failures = [];

    public SushiRecipes(Game game) { }
    public override void StartedNewGame() => pending = GenCommandLine.CommandLineArgPassed("rfe-sushi-recipes") &&
        GenCommandLine.CommandLineArgPassed("quicktest") &&
        GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) && !string.IsNullOrWhiteSpace(path);

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        try
        {
            Find.TickManager.Pause();
            DebugSettings.unlimitedPower = true;
            Map map = Find.CurrentMap;
            Report($"Game {VersionControl.CurrentVersionStringWithRev}; Odyssey={ModsConfig.OdysseyActive}");
            Report(string.Join(", ", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId)));
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
            foreach (var cell in CellRect.CenteredOn(map.Center, 24))
            {
                map.roofGrid.SetRoof(cell, null);
                map.fogGrid.Unfog(cell);
                foreach (var thing in cell.GetThingList(map).ToArray())
                    if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        thing.DeSpawn();
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
            }
            bool active = !GenCommandLine.CommandLineArgPassed("rfe-sushi-absent");
            Check(ModsConfig.IsActive("vanillaexpanded.vcookesushi") == active, "Sushi activation matches test profile");
            Check(ModLister.HasActiveModWithName("Vanilla Cooking Expanded - Sushi") == active, "Sushi display name matches patch condition");
            var table = DefDatabase<ThingDef>.GetNamedSilentFail("VCE_SushiPrepTable");
            if (active)
            {
                Check(table != null && Sushi.All(name => table.AllRecipes.Any(r => r.defName == name)),
                    "Sushi's manual table has all seven recipes");
                Check(DefDatabase<RecipeDef>.GetNamedSilentFail(Surimi) != null, "Surimi definition loaded");
            }
            else Check(table == null, "Sushi excluded from the control profile");
            CheckMachine(map, "PRF_SelfCookerI", new IntVec3(-17, 0, -9), [], active);
            CheckMachine(map, "PRF_SelfCookerII", new IntVec3(-7, 0, -9), Sushi[..4], active);
            CheckMachine(map, "PRF_SelfCookerIII", new IntVec3(7, 0, -9), Sushi, active);
            CheckMachine(map, "PRF_SelfPrepper", new IntVec3(17, 0, -9), [Surimi], active);
            Report(failures.Count == 0 ? "PASS" : $"FAIL ({failures.Count} checks)");
        }
        catch (Exception e) { Report("FAIL " + e); }
        finally { UnityEngine.Application.Quit(); }
    }

    private void CheckMachine(Map map, string machineName, IntVec3 offset, string[] expected, bool active)
    {
        var cell = map.Center + offset;
        var conduit = ThingMaker.MakeThing(ThingDef.Named("PowerConduit"));
        conduit.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(conduit, cell, map);
        var machine = ThingMaker.MakeThing(ThingDef.Named(machineName));
        machine.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(machine, cell, map, Rot4.North);
        machine.TryGetComp<CompPowerTrader>().PowerOn = true;
        var provider = machine.GetType().Assembly;
        Report($"Provider {provider.Location} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(provider.Location)))}");
        // This is the same list supplied to the bill menu by both providers' ITab_Bills patch.
        var menu = provider.GetType("ProjectRimFactory.Common.HarmonyPatches.Patch_ITab_Bills_FillTab", true)
            .GetMethod("GetAllRecipes");
        var recipes = (List<RecipeDef>)menu.Invoke(null, [machine]);
        bool IsSushi(RecipeDef recipe) => recipe != null && (recipe.defName.StartsWith("VCE_CookSushi_") || recipe.defName == Surimi);
        var explicitRecipes = (machine.def.recipes ?? []).Where(IsSushi).Select(r => r.defName).ToArray();
        var actual = recipes.Where(IsSushi).Select(r => r.defName).ToArray();
        string[] wanted = active ? expected : [];
        Report($"{machineName}: explicit [{string.Join(", ", explicitRecipes)}], menu [{string.Join(", ", actual)}]");
        Check(actual.Order().SequenceEqual(wanted.Order()), $"{machineName}: expected each permitted Sushi recipe once");
        Check(explicitRecipes.Order().SequenceEqual(wanted.Order()), $"{machineName}: explicit recipe references resolve");
        Check(recipes.All(r => r != null), $"{machineName}: no null menu recipes");
        foreach (var name in wanted.Where(name => actual.Contains(name)))
            Produce(machine, recipes.First(r => r.defName == name), map);
        machine.DeSpawn();
    }

    private void Produce(Thing machine, RecipeDef recipe, Map map)
    {
        var output = (IntVec3)machine.GetType().GetMethod("OutputCell").Invoke(machine, null);
        var inputs = ((IEnumerable<IntVec3>)machine.GetType().GetProperty("IngredientStackCells").GetValue(machine))
            .Where(c => c != output && c.GetEdifice(map) == null && c.Standable(map)).Distinct().ToArray();
        var bill = new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
        bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor);
        var preferred = new[] { ModsConfig.OdysseyActive ? "Fish_Salmon" : "VCEF_RawCod", "RawRice", "VCE_RawNoriSeaweed", "RawPotatoes", "VCE_SoySauce", "Meat_Human" };
        var ingredientDefs = recipe.ingredients.Select(ingredient => ingredient.filter.AllowedThingDefs
                .Where(d => recipe.fixedIngredientFilter.Allows(d) && d.category == ThingCategory.Item)
                .OrderByDescending(d => preferred.Contains(d.defName)).ThenBy(d => d.defName).FirstOrDefault()).ToArray();
        Check(ingredientDefs.All(d => d != null) && inputs.Length >= ingredientDefs.Length, $"{machine.def.defName}/{recipe.defName}: ingredients available");
        if (ingredientDefs.Any(d => d == null) || inputs.Length < ingredientDefs.Length) return;
        var stocks = new List<Thing>();
        for (int i = 0; i < ingredientDefs.Length; i++)
        {
            var item = ThingMaker.MakeThing(ingredientDefs[i]);
            item.stackCount = item.def.stackLimit;
            bill.ingredientFilter.SetAllow(item.def, true);
            GenSpawn.Spawn(item, inputs[i], map);
            stocks.Add(item);
        }
        ((IBillGiver)machine).BillStack.AddBill(bill);
        Report($"{machine.def.defName}/{recipe.defName}: power={machine.TryGetComp<CompPowerTrader>().PowerOn} shouldDo={bill.ShouldDoNow()} allowed={string.Join(",", stocks.Select(bill.IsFixedOrAllowedIngredient))}");
        int ticks = 0;
        while (ticks++ < 8000 && bill.repeatCount > 0) Find.TickManager.DoSingleTick();
        for (int i = 0; i < 120; i++) Find.TickManager.DoSingleTick();
        int delivered = output.GetThingList(map).Where(t => t.def == recipe.products[0].thingDef).Sum(t => t.stackCount);
        Report($"{machine.def.defName}/{recipe.defName}: repeat={bill.repeatCount} output={delivered}/{recipe.products[0].count} ticks={ticks} ingredients={string.Join(",", ingredientDefs.Select(d => d.defName))}");
        Check(bill.repeatCount == 0 && delivered == recipe.products[0].count, $"{machine.def.defName}/{recipe.defName}: actual order and output");
        ((IBillGiver)machine).BillStack.Delete(bill);
        foreach (var item in stocks.Concat(output.GetThingList(map).Where(t => t.def.category == ThingCategory.Item)).Distinct().ToArray())
            if (item.Spawned) item.DeSpawn();
    }

    private void Check(bool condition, string description)
    {
        Report((condition ? "OK " : "ERROR ") + description);
        if (!condition) failures.Add(description);
    }

    private static void Report(string line) => File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "sushi-results.txt"), line + Environment.NewLine);
}
