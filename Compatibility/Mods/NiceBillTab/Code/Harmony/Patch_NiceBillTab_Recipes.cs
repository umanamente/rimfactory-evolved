using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>
/// Nice Bill Tab draws its own bill tab and reads the recipes of the building type.
/// Our assemblers keep the learned recipes in each building.
/// </summary>
internal static class Patch_NiceBillTab_Recipes
{
    private static readonly FieldInfo Def = AccessTools.Field(typeof(Thing), nameof(Thing.def));
    private static readonly MethodInfo AllRecipes = AccessTools.PropertyGetter(typeof(ThingDef), nameof(ThingDef.AllRecipes));
    private static readonly MethodInfo OwnRecipes = AccessTools.Method(typeof(Patch_ITab_Bills_FillTab), nameof(Patch_ITab_Bills_FillTab.GetAllRecipes));

    internal static void Install(Harmony harmony)
    {
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
            m.PackageIdPlayerFacing.Equals("andromeda.nicebilltab", StringComparison.OrdinalIgnoreCase));
        if (mod == null) return;

        // The list of recipes, both menus that paste a bill, and the prototypes of Research Reinvented.
        bool list = false;
        foreach (var type in mod.assemblies.loadedAssemblies.Where(a => a.GetName().Name == "NiceBillTab")
                     .SelectMany(a => new[] { "Utils", "TabBillsDrawer", "ResearchReinventedIntegration" }.Select(name => a.GetType("NiceBillTab." + name)))
                     .Where(type => type != null))
        foreach (var method in AccessTools.GetDeclaredMethods(type))
        {
            if (method.IsAbstract || method.ContainsGenericParameters || !ReadsType(method)) continue;
            harmony.Patch(method, transpiler: new HarmonyMethod(typeof(Patch_NiceBillTab_Recipes), nameof(Transpiler)));
            list |= method.Name == "GetAvailableRecipes";
        }
        if (list) Log.Message("RimFactory Evolved - Nice Bill Tab compatibility applied");
        else Log.Warning("RimFactory Evolved - Nice Bill Tab compatibility could not be applied");
    }

    private static bool ReadsType(MethodInfo method)
    {
        try { return PatchProcessor.GetOriginalInstructions(method).Any(i => i.Calls(AllRecipes)); }
        // A method can refer to a mod that is not installed.
        catch (Exception e) when (e is TypeLoadException or System.IO.FileNotFoundException) { return false; }
    }

    // Replaces table.def.AllRecipes with the recipes of the table itself.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        for (int i = 1; i < code.Count; i++)
        {
            if (!code[i].Calls(AllRecipes) || !code[i - 1].LoadsField(Def)) continue;
            code[i - 1].opcode = OpCodes.Nop;
            code[i - 1].operand = null;
            code[i].opcode = OpCodes.Call;
            code[i].operand = OwnRecipes;
        }
        return code;
    }
}
