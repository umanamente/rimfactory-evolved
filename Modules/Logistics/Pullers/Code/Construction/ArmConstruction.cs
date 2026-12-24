using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

[StaticConstructorOnStartup]
internal static class ArmConstruction
{
    internal static readonly InspectTabBase Filter = InspectTabManager.GetSharedInstance(typeof(ITab_Filter));

    static ArmConstruction()
    {
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.blueprintDef == null || def.frameDef == null ||
                !typeof(Building_ItemPuller).IsAssignableFrom(def.thingClass) || !Building_ItemPuller.IsArmDef(def))
                continue;

            foreach (var site in new[] { def.blueprintDef, def.frameDef })
            {
                site.comps = [.. site.comps, new CompProperties(typeof(CompArmConstruction))];
                // The inspect pane checks the generated def before asking the thing for tabs.
                site.inspectorTabsResolved = [.. site.inspectorTabsResolved ?? [], Filter];
            }
        }
    }
}

// Frame only exposes the building's tabs for storage groups. An arm has no group.
[HarmonyPatch(typeof(Frame), nameof(Frame.GetInspectTabs))]
internal static class ArmFrameTabs
{
    private static void Postfix(Frame __instance, ref IEnumerable<InspectTabBase> __result)
    {
        if (__instance.TryGetComp<CompArmConstruction>() != null)
            __result = __result.Append(ArmConstruction.Filter);
    }
}

internal sealed class CompArmConstruction : CompConstructionSettings, IStoreSettingsParent
{
    private ArmTarget target;
    internal ArmTarget Target => target ??= new ArmTarget(parent);
    private StorageSettings filter;
    private ThingDef Definition => (ThingDef)parent.def.entityDefToBuild;

    public bool StorageTabVisible => true;
    public StorageSettings GetStoreSettings() => filter ??= Building_ItemPuller.DefaultFilter(Definition);
    public StorageSettings GetParentStoreSettings() => Definition.building?.fixedStorageSettings;
    public void Notify_SettingsChanged() { }

    public override void PostExposeData()
    {
        Scribe_Deep.Look(ref filter, "rfeArmFilter");
        Scribe_Values.Look(ref Target.Offset, "rfeArmOutput", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && !TransitMotion.ValidOutput(Target.Offset))
            Target.Offset = -1;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!parent.Spawned || parent.Faction != Faction.OfPlayer) yield break;
        foreach (var gizmo in StorageSettingsClipboard.CopyPasteGizmosFor(GetStoreSettings()))
            yield return gizmo;
        yield return new RouteCommand(parent, Target.Route);
    }

    internal override void OnCreated(Thing next, Map map)
    {
        if (next is Building_ItemPuller arm)
        {
            if (filter != null) arm.GetStoreSettings().CopyFrom(filter);
            Target.Apply(arm);
        }
        else if (next.TryGetComp<CompArmConstruction>() is { } site)
        {
            site.filter = filter;
            site.target = Target;
            site.target.Owner = next;
        }
    }
}

// An open route window follows the same order through blueprint, frame and building.
internal sealed class ArmTarget(Thing owner)
{
    internal Thing Owner = owner;
    internal int Offset = -1;
    internal static ArmTarget For(Thing thing) => thing switch
    {
        Building_ItemPuller { IsArm: true } => new ArmTarget(thing),
        Blueprint_Build or Frame => thing.TryGetComp<CompArmConstruction>()?.Target,
        _ => null
    };

    internal ArmRoute Route
    {
        get => Owner is Building_ItemPuller arm ? arm.Route :
            ArmRoute.FromFacing(Owner.Rotation.AsInt, Offset,
                Owner.def.entityDefToBuild.GetModExtension<ModExtension_Puller>()?.outputSides == true);
        set
        {
            if (value.Input == value.Output || !Owner.Spawned) return;
            if (Owner is Building_ItemPuller arm)
                arm.SetRoute(new Rot4(value.Input), new Rot4(value.Output));
            else
            {
                Owner.Rotation = new Rot4(value.Facing);
                Offset = value.Bend;
            }
        }
    }

    internal void Apply(Building_ItemPuller arm)
    {
        var route = Route;
        Owner = arm;
        Route = route;
    }
}
