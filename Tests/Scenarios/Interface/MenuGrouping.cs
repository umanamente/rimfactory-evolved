using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

internal static class MenuGrouping
{
    public static void Run(bool disable, Action<string> report)
    {
        DebugSettings.godMode = true;
        string[] targets =
        [
            "PRF_StoneWorks", "PRF_Recycler", "PRF_MetalRefinery", "PRF_Sprinkler_I",
            "PRF_RecipeDatabase", "PRF_Slaughterhouse", "PRF_IOPort_I", "PRF_MeatGrinder",
            "PRF_FermentingBarrel", "PRF_SelfPrepper"
        ];
        string[] controls =
        [
            "PRF_SelfCookerI", "PRF_SelfCookerII", "PRF_SelfCookerIII", "PRF_Sprinkler_II",
            "PRF_IOPort_II", "PRF_TypeOneAssembler_I", "PRF_Shearer", "PRF_Slaughterhouse_II"
        ];
        var menu = DefDatabase<DesignationCategoryDef>.AllDefs.SelectMany(d => d.AllResolvedDesignators)
            .Distinct().ToArray();
        var direct = menu.OfType<Designator_Build>().ToArray();
        var nested = menu.OfType<Designator_Dropdown>().SelectMany(d => d.Elements.OfType<Designator_Build>()).ToArray();
        var failures = new List<string>();
        foreach (var name in targets.Concat(controls))
        {
            if (name == "PRF_Slaughterhouse_II" && DefDatabase<ThingDef>.GetNamedSilentFail(name) == null)
                continue;
            var def = ThingDef.Named(name);
            int separate = direct.Count(b => b.PlacingDef == def && b.Visible);
            int grouped = nested.Count(b => b.PlacingDef == def && b.Visible);
            bool split = disable && targets.Contains(name);
            bool ok = (def.designatorDropdown == null) == split &&
                separate == (split ? 1 : 0) && grouped == (split ? 0 : 1);
            report($"{name} group={def.designatorDropdown?.defName ?? "-"} separate={separate} nested={grouped} ok={ok}");
            if (!ok) failures.Add(name);
        }
        foreach (var def in DefDatabase<ThingDef>.AllDefs.Where(d => d.defName.StartsWith("PRF_") &&
                     d.designationCategory != null && !targets.Contains(d.defName)).OrderBy(d => d.defName))
            report($"control {def.defName} {def.designatorDropdown?.defName ?? "-"}");
        if (failures.Count > 0)
            throw new InvalidOperationException($"Disable grouping={disable}, incorrect menu entries: {string.Join(", ", failures)}");
    }
}
