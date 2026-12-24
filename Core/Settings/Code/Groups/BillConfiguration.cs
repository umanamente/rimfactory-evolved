using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal static class BillConfiguration
{
    private static readonly System.Reflection.FieldInfo CustomName = AccessTools.Field(typeof(Bill_Production), "playerCustomName");
    internal static ThingStyleDef ProductStyle(Bill bill, ThingDef product)
    {
        if (!ModsConfig.IdeologyActive || product == null) return null;
        return bill.globalStyle
            ? Faction.OfPlayer?.ideos?.PrimaryIdeo?.style?.StyleForThingDef(product)?.styleDef
            : bill.style;
    }

    internal static Bill Snapshot(Bill source)
    {
        var copy = source.Clone();
        if (ReferenceEquals(copy.ingredientFilter, source.ingredientFilter))
        {
            copy.ingredientFilter = new ThingFilter();
            copy.ingredientFilter.CopyAllowancesFrom(source.ingredientFilter);
        }
        copy.billStack = null;
        copy.graphicIndexOverride = source.graphicIndexOverride;
        copy.InitializeAfterClone();
        return copy;
    }

    internal static bool SameFilter(ThingFilter a, ThingFilter b) =>
        a.AllowedDefCount == b.AllowedDefCount && a.AllowedThingDefs.All(b.Allows) &&
        a.AllowedHitPointsPercents.Equals(b.AllowedHitPointsPercents) &&
        a.AllowedQualityLevels.Equals(b.AllowedQualityLevels) &&
        a.AllowedMentalBreakChance.Equals(b.AllowedMentalBreakChance) &&
        DefDatabase<SpecialThingFilterDef>.AllDefs.All(def => a.Allows(def) == b.Allows(def));

    internal static bool Same(Bill a, Bill b, bool count, bool target = true)
    {
        if (a.recipe != b.recipe || a.GetType() != b.GetType() || a.suspended != b.suspended ||
            a.precept != b.precept || a.style != b.style || a.globalStyle != b.globalStyle ||
            a.graphicIndexOverride != b.graphicIndexOverride || a.xenogerm != b.xenogerm ||
            a.PawnRestriction != b.PawnRestriction || a.SlavesOnly != b.SlavesOnly ||
            a.MechsOnly != b.MechsOnly || a.NonMechsOnly != b.NonMechsOnly ||
            a.ingredientSearchRadius != b.ingredientSearchRadius ||
            !a.allowedSkillRange.Equals(b.allowedSkillRange) || !SameFilter(a.ingredientFilter, b.ingredientFilter)) return false;
        if (a is not Bill_Production x || b is not Bill_Production y) return true;
        return x.repeatMode == y.repeatMode && (!count || x.repeatCount == y.repeatCount) &&
            Equals(CustomName.GetValue(x), CustomName.GetValue(y)) && (!target || x.targetCount == y.targetCount) &&
            x.pauseWhenSatisfied == y.pauseWhenSatisfied && x.unpauseWhenYouHave == y.unpauseWhenYouHave &&
            x.includeEquipped == y.includeEquipped && x.includeTainted == y.includeTainted &&
            x.hpRange.Equals(y.hpRange) && x.qualityRange.Equals(y.qualityRange) &&
            x.limitToAllowedStuff == y.limitToAllowedStuff && x.GetStoreMode() == y.GetStoreMode() &&
            x.GetSlotGroup() == y.GetSlotGroup() && x.GetIncludeSlotGroup() == y.GetIncludeSlotGroup();
    }

    // Keep the local identity so native windows and in-flight work can still resolve their bill.
    internal static void Apply(Bill source, Bill target, bool count)
    {
        target.precept = source.precept;
        target.style = source.style;
        target.globalStyle = source.globalStyle;
        target.graphicIndexOverride = source.graphicIndexOverride;
        target.xenogerm = source.xenogerm;
        target.suspended = source.suspended;
        target.ingredientSearchRadius = source.ingredientSearchRadius;
        target.allowedSkillRange = source.allowedSkillRange;
        target.ingredientFilter.CopyAllowancesFrom(source.ingredientFilter);
        target.SetPawnRestriction(source.PawnRestriction);
        if (source.SlavesOnly) target.SetAnySlaveRestriction();
        if (source.MechsOnly) target.SetAnyMechRestriction();
        if (source.NonMechsOnly) target.SetAnyNonMechRestriction();
        if (source is not Bill_Production x || target is not Bill_Production y) return;
        CustomName.SetValue(y, CustomName.GetValue(x));
        y.repeatMode = x.repeatMode;
        if (count) y.repeatCount = x.repeatCount;
        y.targetCount = x.targetCount;
        y.pauseWhenSatisfied = x.pauseWhenSatisfied;
        y.unpauseWhenYouHave = x.unpauseWhenYouHave;
        y.includeEquipped = x.includeEquipped;
        y.includeTainted = x.includeTainted;
        y.hpRange = x.hpRange;
        y.qualityRange = x.qualityRange;
        y.limitToAllowedStuff = x.limitToAllowedStuff;
        y.SetStoreMode(x.GetStoreMode(), x.GetSlotGroup());
        y.SetIncludeGroup(x.GetIncludeSlotGroup());
    }

    internal static bool RecipeAvailable(Building_WorkTable machine, Bill bill) =>
        machine is SAL3.Things.Assemblers.Building_DynamicBillGiver dynamicBillGiver
            ? dynamicBillGiver.Recipes.Contains(bill.recipe) : machine.def.AllRecipes.Contains(bill.recipe);

    internal static Bill ForMachine(Bill source, Building_WorkTable machine, Map sourceMap)
    {
        var copy = Snapshot(source);
        copy.billStack = machine.BillStack;
        if (copy is Bill_Production production) production.paused = false;
        var targetMap = machine.Map ?? sourceMap;
        if (sourceMap != targetMap)
        {
            copy.SetAnyPawnRestriction();
            copy.xenogerm = null;
        }
        ClearInvalidLinks(copy, targetMap);
        return copy;
    }

    internal static bool HasInvalidLinks(Bill bill, Map map) => bill is Bill_Production p &&
        (p.GetIncludeSlotGroup() is { } include && !ValidSlot(include, map) ||
         p.GetStoreMode() == BillStoreModeDefOf.SpecificStockpile && !ValidSlot(p.GetSlotGroup(), map));

    internal static void ClearInvalidLinks(Bill bill, Map map)
    {
        if (bill is not Bill_Production p) return;
        if (p.GetIncludeSlotGroup() is { } include && !ValidSlot(include, map)) p.SetIncludeGroup(null);
        if (p.GetStoreMode() == BillStoreModeDefOf.SpecificStockpile && !ValidSlot(p.GetSlotGroup(), map))
            p.SetStoreMode(BillStoreModeDefOf.BestStockpile);
    }

    private static bool ValidSlot(ISlotGroup slot, Map map) => slot switch
    {
        SlotGroup individual => individual.parent.Map == map && map.haulDestinationManager.AllGroups.Contains(individual),
        StorageGroup group => group.Map == map && group.CellsList.Count > 0,
        _ => false
    };

}
