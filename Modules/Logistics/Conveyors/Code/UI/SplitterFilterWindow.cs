using System;
using System.Linq;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class SplitterFilterWindow : Window
{
    private readonly SplitterRouteWindow owner;
    private readonly SplitterSide[] recipients;
    private readonly ThingFilter filter;
    private readonly ThingFilterUI.UIState uiState = new();
    private readonly bool group;
    private readonly bool mixed;
    private static ThingFilter defaults;

    private static ThingFilter DefaultFilter
    {
        get
        {
            if (defaults != null) return defaults;
            defaults = new ThingFilter();
            defaults.SetAllowAll(ThingFilterHelper.FilterConfigParentNoAnimalNoPlants);
            return defaults;
        }
    }

    private static ThingFilter For(SplitterSide side) => side.Output?.Filter ?? DefaultFilter;

    private static bool Same(ThingFilter a, ThingFilter b)
    {
        if (ReferenceEquals(a, b)) return true;
        return a.AllowedDefCount == b.AllowedDefCount &&
            a.AllowedThingDefs.All(b.Allows) &&
            a.AllowedHitPointsPercents.Equals(b.AllowedHitPointsPercents) &&
            a.AllowedQualityLevels.Equals(b.AllowedQualityLevels) &&
            a.AllowedMentalBreakChance.Equals(b.AllowedMentalBreakChance) &&
            DefDatabase<SpecialThingFilterDef>.AllDefsListForReading.All(s => a.Allows(s) == b.Allows(s));
    }

    internal static string Summary(SplitterSide[] sides)
    {
        if (sides.Length == 0) return SplitterRouteWindow.T("Filter");
        var first = For(sides[0]);
        if (sides.Skip(1).Any(side => !Same(first, For(side)))) return SplitterRouteWindow.T("MixedFilters");
        if (Same(first, DefaultFilter)) return SplitterRouteWindow.T("AllItems");
        return SplitterRouteWindow.F("AllowedDefs", first.AllowedDefCount);
    }

    internal SplitterFilterWindow(SplitterRouteWindow window, SplitterSide[] sides)
    {
        owner = window;
        recipients = sides;
        group = sides.Length > 1;
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
        if (group)
        {
            var source = For(sides[0]);
            mixed = sides.Skip(1).Any(side => !Same(source, For(side)));
            filter = new ThingFilter();
            filter.CopyAllowancesFrom(source);
        }
        else
        {
            filter = sides[0].Settings.Filter;
        }
    }

    public override Vector2 InitialSize => new(Math.Min(505, UI.screenWidth - 16), Math.Min(620, UI.screenHeight - 16));

    private SplitterSide Current(SplitterSide side) => SplitterSide.Read(side.Table, side.Direction);

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!owner.IsOpen || !owner.SelectionValid || (!group &&
            (!Current(recipients[0]).Editable || Current(recipients[0]).Output?.Filter != filter)))
            Close(false);
    }

    private void Apply()
    {
        if (!owner.SelectionValid) return;
        foreach (var old in recipients)
        {
            var side = Current(old);
            if (side.Editable) side.Settings.CopyAllowancesFrom(filter);
        }
        Close();
    }

    public override void PostClose()
    {
        base.PostClose();
        owner.InvalidateFilterSummary();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 35, 32), SplitterRouteWindow.T("Filter") +
            " · " + recipients[0].Direction.ToStringHuman());
        Text.Font = GameFont.Small;
        float top = inRect.y + 33;
        if (group)
        {
            Widgets.Label(new Rect(inRect.x, top, inRect.width, 27),
                SplitterRouteWindow.F(mixed ? "GroupFilterMixed" : "GroupFilterTip", recipients.Length));
            top += 30;
        }
        var area = new Rect(inRect.x, top, inRect.width, inRect.yMax - top - (group ? 41 : 3));
        ThingFilterUI.DoThingFilterConfigWindow(area, uiState, filter, ThingFilterHelper.FilterConfigParentNoAnimalNoPlants);
        if (!group) return;
        float width = (inRect.width - 8) / 2;
        var cancel = new Rect(inRect.x, inRect.yMax - 33, width, 33);
        var apply = new Rect(cancel.xMax + 8, cancel.y, width, 33);
        if (Widgets.ButtonText(cancel, "Cancel".Translate())) Close();
        if (Widgets.ButtonText(apply, SplitterRouteWindow.F("ApplyFilter", recipients.Length))) Apply();
    }
}
