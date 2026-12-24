using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private Designator_Dropdown showing;

    public override void GameComponentOnGUI()
    {
        if (showing != null && !done)
            showing.GizmoOnGUI(new Vector2(56, 112), 100, new GizmoRenderParms());
    }

    private IEnumerable<int> Architecture()
    {
        DebugSettings.godMode = true;
        yield return 4;
        var all = DefDatabase<DesignationCategoryDef>.AllDefs.SelectMany(d => d.AllResolvedDesignators).Distinct().ToArray();
        foreach (var entry in all.OfType<Designator_Build>().Where(b => b.Visible && b.PlacingDef.modContentPack?.PackageId == DisplayPlan.Active[2]))
        {
            var thing = entry.PlacingDef;
            result.Icons.Add(new BuildIcon(null, thing.defName, entry.LabelCap, thing.uiIconPath, entry.icon?.name,
                entry.icon != null && entry.icon != BaseContent.BadTex, thing.designatorDropdown == null,
                (thing.uiIconPath.NullOrEmpty() ? thing.uiIcon : ContentFinder<Texture2D>.Get(thing.uiIconPath, false)) == entry.icon, null));
        }
        var groups = all.OfType<Designator_Dropdown>().Where(d => d.Elements.OfType<Designator_Build>()
                .Any(b => b.PlacingDef.modContentPack?.PackageId == DisplayPlan.Active[2])).ToArray();
        var setup = AccessTools.Method(typeof(Designator_Dropdown), "SetupFloatMenu");
        var options = AccessTools.Field(typeof(FloatMenu), "options");
        var image = AccessTools.Field(typeof(FloatMenuOption), "iconTex");
        var material = AccessTools.Field(typeof(FloatMenuOption), "shownItem");
        foreach (var group in groups)
        {
            var entries = group.Elements.OfType<Designator_Build>().Where(b => b.Visible).ToArray();
            if (entries.Length == 0) continue;
            var def = entries[0].PlacingDef.designatorDropdown;
            var menu = (FloatMenu)setup.Invoke(group, [null]);
            var choices = (List<FloatMenuOption>)options.GetValue(menu);
            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var thing = entry.PlacingDef;
                group.SetActiveDesignator(entry);
                bool main = group.icon == entry.icon && entry.icon != null && entry.icon != BaseContent.BadTex;
                var expected = def.defName == "PRF_MinersGroup" && thing.uiIconPath?.EndsWith("Preview") == true
                    ? ContentFinder<Texture2D>.Get(thing.uiIconPath[..^7] + "Icon", false) : entry.icon;
                var small = choices.Count == entries.Length ? (Texture2D)image.GetValue(choices[i]) : null;
                bool expanded = def.iconSource == DesignatorDropdownGroupDef.IconSource.Placed && small != null &&
                    material.GetValue(choices[i]) == null && small == expected && small != BaseContent.BadTex;
                bool matches = thing.uiIconPath.NullOrEmpty() ? entry.icon == thing.uiIcon :
                    ContentFinder<Texture2D>.Get(thing.uiIconPath, false) == entry.icon;
                result.Icons.Add(new BuildIcon(def.defName, thing.defName, entry.LabelCap, thing.uiIconPath, entry.icon?.name,
                    main, expanded, matches, small?.name));
            }
            var featured = entries.FirstOrDefault(e => e.PlacingDef.defName is "PRF_SelfCookerI" or "PRF_IOPort_I" or "PRF_DeepQuarry_mkI");
            if (featured == null) continue;
            group.SetActiveDesignator(featured);
            showing = group;
            menu.vanishIfMouseDistant = false;
            Find.WindowStack.Add(menu);
            menu.windowRect = new Rect(155, 90, menu.InitialSize.x, menu.InitialSize.y);
            yield return 7;
            string shot = featured.PlacingDef.defName switch { "PRF_IOPort_I" => "ports", "PRF_SelfCookerI" => "build", _ => "drills" };
            Shot(shot, new Rect(50, 80, menu.InitialSize.x + 120, menu.InitialSize.y + 25));
            yield return 5;
            menu.Close(false);
            showing = null;
        }
        var bad = result.Icons.Where(x => !x.Main || !x.Dropdown || !x.Matches).Select(x => x.Def).ToList();
        Check("icons", groups.Length != 0 && bad.Count == 0 && result.Icons.Any(x => x.Def == "PRF_IOPort_I") &&
            result.Icons.Any(x => x.Def == "PRF_SelfCookerI"), $"Groups {groups.Length}, icons {result.Icons.Count}, bad: {string.Join(",", bad)}");
        result.Definitions.AddRange(GenDefDatabase.AllDefTypesWithDatabases()
            .SelectMany(type => GenDefDatabase.GetAllDefsInDatabaseForDef(type)
                .Where(d => d.modContentPack?.PackageId == DisplayPlan.Active[2])
                .Select(d => $"{type.Name}/{d.defName}")).OrderBy(x => x));
        var defs = result.Definitions.ToHashSet();
        foreach (var package in LanguageDatabase.activeLanguage.defInjections)
            foreach (var injection in package.injections.Values)
                if (injection.injected && !injection.isPlaceholder && defs.Contains(package.defType.Name + "/" + injection.DefName))
                    result.Injected.Add(package.defType.Name + "/" + injection.path);
    }
}
