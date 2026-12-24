using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.SAL3.Tools;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

public static class PRF_ChangedDefTracker
{
    public static List<ThingDef> OriginalThingDefs = [];
    public static List<ResearchProjectDef> OriginalResearchProjectDefs = [];
}

internal class PRF_CustomizeDefs
{
    public static readonly string[] ExcludeScenario = ["PRF_FactoryEntrepreneur"];
    private static readonly HashSet<string> Buildings =
    [
        "PRF_DeepQuarry_mkI", "PRF_DeepQuarry_mkII", "PRF_DeepQuarry_mkIII",
        "PRF_BillTypeMiner_I", "PRF_AutoCrafterSimple", "PRF_AutoCrafter",
        "PRF_TheArtMachine", "PRF_TheArtMaster", "PRF_OverclockedAutoAssembler",
        "PRF_OverclockedAutoAssemblerII", "PRF_SALAutoCooker", "PRF_SALAutoMinerI",
        "PRF_GodlyCrafter", "PRF_StoneWorks", "PRF_Recycler",
        "PRF_MrTsArtMachine", "PRF_MetalRefinery", "PRF_PartAssembler",
        "PRF_DroneCultivator_I", "PRF_DroneCultivator_II", "PRF_DroneCultivator_II_sun",
        "PRF_DroneCultivator_III", "PRF_OldTypeCultivator_I", "PRF_OldTypeCultivator_Sun",
        "PRF_OldTypeCultivator_Xl", "PRF_SelfCookerI", "PRF_SelfCookerII",
        "PRF_SelfCookerIII", "PRF_MeatGrinder", "PRF_FermentingBarrel",
        "PRF_Slaughterhouse", "PRF_AssemblerGroup", "PRF_RecipeDatabase",
        "PRF_Shearer", "PRF_Milker", "PRF_GenericAnimalHarvester",
        "PRF_GenericAnimalHarvester_II", "PRF_Sprinkler_I", "PRF_Sprinkler_II",
        "PRF_MineShaft", "PRF_MiniHelper", "PRF_MiniDroneColumn",
        "PRF_TypeOneAssembler_I", "PRF_TypeTwoAssembler_I", "PRF_TypeTwoAssembler_II",
        "PRF_TypeTwoAssembler_III", "PRF_FurnaceI", "PRF_FurnaceII",
        "PRF_FurnaceIII", "PRF_SelfPrepper", "PRF_Factory_Supplier",
        "PRF_ResearchTerminal", "TableRoboticMachining", "PRF_4k_Battery",
        "PRF_16k_Battery", "PRF_64k_Battery", "PRF_256k_Battery",
        "PRF_FloorLampArrow", "PRF_RedFloorLampArrow", "PRF_GreenFloorLampArrow",
        "PRF_FloorLampX", "PRF_FloorInput", "PRF_FloorOutput",
        "PRF_IconClothes", "PRF_IconSkull", "PRF_IconToxic",
        "PRF_IconPower", "PRF_IconGears", "PRF_IconGun",
        "PRF_IconGasmask", "PRF_IconFire", "PRF_IconCold",
        "PRF_IconDanger", "PRF_IconExit", "PRF_IconPrison",
        "PRF_IconResearch", "PRF_IconHospital", "PRF_IconBarbedWire",
        "PRF_MiniHelperAtomic", "PRF_MiniHelperFishing", "PRF_T1_Aquaculture",
        "PRF_T2_Aquaculture", "PRF_FishFood",
    ];
    private static readonly HashSet<string> Components =
    [
        "PRF_RoboticArm", "PRF_ElectronicChip_I", "PRF_ElectronicChip_II",
        "PRF_ElectronicChip_III", "PRF_DroneModule", "PRF_DataDisk",
        "PRF_MachineFrame_I", "PRF_MachineFrame_II", "PRF_MachineFrame_III",
    ];
    private static readonly HashSet<string> Research =
    [
        "PRF_AutomaticFarmingI", "PRF_AutomaticFarmingII", "PRF_AutomaticFarmingIII",
        "PRF_BasicDrones", "PRF_ImprovedDrones", "PRF_AdvancedDrones",
        "PRF_AutonomousMining", "PRF_AutonomousMiningII", "PRF_AutonomousMiningIII",
        "PRF_SALResearchI", "PRF_SALResearchII", "PRF_SALResearchIII",
        "PRF_SALResearchIV", "PRF_SALResearchV", "PRF_SALResearchVII",
        "PRF_SALResearchVI", "PRF_SALResearchVIII", "PRF_SALGodlyCrafting",
        "PRF_EnhancedBatteries", "PRF_LargeBatteries", "PRF_VeryLargeBatteries",
        "PRF_UniversalAutocrafting", "PRF_SelfCorrectingAssemblers", "PRF_SelfCorrectingAssemblersII",
        "PRF_MetalRefining", "PRF_AnimalStations", "PRF_AnimalStationsII",
        "PRF_AnimalStationsIII", "PRF_SelfCooking", "PRF_SelfCookingII",
        "PRF_MachineLearning", "PRF_MagneticTape", "PRF_CoreTierO",
        "PRF_CoreTierI", "PRF_CoreTierII", "PRF_CoreTierIII",
        "PRF_CoreTierIV",
    ];
    private static readonly HashSet<string> Traders =
    [
        "PRF_Factory_Supplier",
    ];
    private static readonly HashSet<string> Recipes =
    [
        "Make_PRF_FishFood",
    ];

    private static readonly HashSet<string> HiddenScenarios = [];
    private static readonly HashSet<DesignationCategoryDef> Menus = [];
    private static readonly Stack<Action> Restore = new();
    private static bool active;

    public static void ToggleLiteMode(bool remove = true)
    {
        if (remove == active)
        {
            if (!remove) HiddenScenarios.Clear();
            return;
        }

        // Change availability only. Saved objects, indices and ongoing research still refer to
        // the same registered definitions. Capture fresh references for every transition.
        if (remove)
        {
            try
            {
                Apply();
            }
            catch
            {
                Undo();
                throw;
            }
        }
        else
        {
            Undo();
        }

        active = remove;
        ArchitectMenu_ClearCache();
        Menus.Clear();
        ScenarioLister.MarkDirty();
        if (ProjectRimFactory_ModComponent.ModSupport_ReserchPal)
            ProjectRimFactory_ModComponent.ModSupport_ReserchPal_ResetLayout?.Invoke(null, null);
        else if (ProjectRimFactory_ModComponent.ModSupport_ReserchPowl)
            ProjectRimFactory_ModComponent.ModSupport_ReserchPowl_ResetLayout?.Invoke(null, null);
        else if (ProjectRimFactory_ModComponent.ModSupport_ResearchTreeContinued)
            ProjectRimFactory_ModComponent.ModSupport_ResearchTreeContinued_ResetLayout?.Invoke(null, [true]);
    }

    private static void Undo()
    {
        HiddenScenarios.Clear();
        while (Restore.Count > 0) Restore.Pop()();
    }

    private static void Apply()
    {
        RemoveScenario([.. ExcludeScenario]);
        foreach (var trader in DefDatabase<TraderKindDef>.AllDefs.Where(t => Traders.Contains(t.defName)))
        {
            var weight = trader.commonality;
            Restore.Push(() => trader.commonality = weight);
            trader.commonality = 0;
        }

        foreach (var project in DefDatabase<ResearchProjectDef>.AllDefs)
        {
            Filter(project.prerequisites, Research, value => project.prerequisites = value);
            Filter(project.requiredResearchFacilities, Buildings, value => project.requiredResearchFacilities = value);
        }

        var parts = new Dictionary<ThingDef, List<(ThingDef, int)>>();
        foreach (var recipe in DefDatabase<RecipeDef>.AllDefs)
        {
            if (Recipes.Contains(recipe.defName))
            {
                var users = recipe.recipeUsers;
                Restore.Push(() => recipe.recipeUsers = users);
                recipe.recipeUsers = [];
            }

            if (recipe.products is not [{ count: 1 } product] || !Components.Contains(product.thingDef.defName)
                || recipe.ingredients is not { Count: > 0 } || parts.ContainsKey(product.thingDef)
                || recipe.ingredients.Any(i => !i.IsFixedIngredient || i.GetBaseCount() < 1)) continue;

            parts[product.thingDef] = recipe.ingredients.ConvertAll(i =>
                (i.FixedIngredient, (int)i.GetBaseCount()));
        }

        foreach (var thing in DefDatabase<ThingDef>.AllDefs)
        {
            if (Buildings.Contains(thing.defName) && thing.designationCategory is { } category)
            {
                Menus.Add(category);
                Restore.Push(() => thing.designationCategory = category);
                thing.designationCategory = null;
            }
            Filter(thing.recipes, Recipes, value => thing.recipes = value);
            var original = thing.costList;
            if (Buildings.Contains(thing.defName) || original == null || !original.Exists(c => parts.ContainsKey(c.thingDef))) continue;
            var expanded = LiteCosts.ExpandCosts(original.ConvertAll(c => (c.thingDef, c.count)), parts);
            if (expanded == null) continue;

            var tracker = ProjectRimFactory_ModSettings.defTracker;
            tracker.AddDefaultValue(thing.defName, "alterdDef", thing);
            tracker.AddDefaultValue(thing.defName, "costList",
                original.ConvertAll(c => new ThingDefCountClass(c.thingDef, c.count)));
            Restore.Push(() => thing.costList = original);
            thing.costList = expanded.ConvertAll(c => new ThingDefCountClass(c.part, c.count));
        }
    }

    private static void Filter<T>(List<T> values, HashSet<string> hidden, Action<List<T>> assign) where T : Def
    {
        if (values == null || !values.Exists(d => d != null && hidden.Contains(d.defName))) return;
        Restore.Push(() => assign(values));
        assign(values.FindAll(d => d == null || !hidden.Contains(d.defName)));
    }

    public static void ArchitectMenu_ClearCache()
    {
        foreach (var category in DefDatabase<DesignationCategoryDef>.AllDefs)
        {
            if (!Menus.Contains(category) && category.defName is not ("Power" or "Industrial")) continue;
            category.DirtyCache();
            category.ResolveReferences();
        }
        foreach (var table in DefDatabase<ThingDef>.AllDefs.Where(t => t.IsWorkTable))
            ReflectionUtility.AllRecipesCached?.SetValue(table, null);
    }

    public static void RemoveScenario(List<string> defNames)
    {
        HiddenScenarios.UnionWith(defNames);
        ScenarioLister.MarkDirty();
    }

    internal static bool Visible(Scenario scenario) =>
        !HiddenScenarios.Any(name => DefDatabase<ScenarioDef>.GetNamedSilentFail(name)?.scenario == scenario);

    [HarmonyPatch(typeof(MainTabWindow_Research), nameof(MainTabWindow_Research.VisibleResearchProjects), MethodType.Getter)]
    private static class ResearchList
    {
        private static List<ResearchProjectDef> source;
        private static List<ResearchProjectDef> filtered;

        private static void Postfix(ref List<ResearchProjectDef> __result)
        {
            if (!active) return;
            if (source != __result)
            {
                source = __result;
                filtered = source.FindAll(d => !Research.Contains(d.defName));
            }
            __result = filtered;
        }
    }
}
