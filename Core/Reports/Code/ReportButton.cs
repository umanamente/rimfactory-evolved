using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ModReports;

/// <summary>A small button next to the information button of every building of the mod. It opens the report for this building.</summary>
[StaticConstructorOnStartup]
[HarmonyPatch(typeof(MainTabWindow_Inspect), nameof(MainTabWindow_Inspect.DoInspectPaneButtons))]
internal static class ReportButton
{
    private const float Size = 24;
    private static readonly Texture2D Bug = ContentFinder<Texture2D>.Get(ReportMod.Current.Icon);
    // The information button next to it has the same grey.
    private static readonly Color Idle = new(.89f, .89f, .89f), Warning = new(.94f, .8f, .51f);

    /// <summary>Where the button was drawn last, in screen coordinates.</summary>
    internal static Rect Place { get; private set; }

    internal static bool Supports(Thing thing) =>
        thing is Building and not Frame && thing.def.modContentPack == ReportMod.Current.Content;

    private static bool Prepare() => ReportMod.Current.HasButtons;

    private static void Postfix(MainTabWindow_Inspect __instance, Rect rect, ref float lineEndWidth)
    {
        if (Find.Selector.SingleSelectedThing is not { } thing || !Supports(thing)) return;
        // The game keeps the place of the button "Next" free without counting it.
        float unused = __instance.ShouldShowSelectNextInCellButton ? 0 : Size;
        var place = new Rect(rect.width - lineEndWidth - unused - Size, 0, Size, Size);
        lineEndWidth += Size;
        Place = UI.GUIToScreenRect(place);
        TooltipHandler.TipRegion(place, ReportUi.Tr("Title"));
        if (Widgets.ButtonImage(place, Bug, ReportMod.Current.Warns(thing) ? Warning : Idle)) ReportWindow.Open();
    }
}
