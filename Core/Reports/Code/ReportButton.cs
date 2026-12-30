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
    private static readonly Texture2D Bug = ContentFinder<Texture2D>.Get(ReportMod.Current.Icon);
    private static readonly Color Warning = new(.94f, .8f, .51f);

    /// <summary>Where the button was drawn last, in screen coordinates.</summary>
    internal static Rect Place { get; private set; }

    internal static bool Supports(Thing thing) =>
        thing is Building and not Frame && thing.def.modContentPack == ReportMod.Current.Content;

    private static bool Prepare() => ReportMod.Current.HasButtons;

    private static void Postfix(MainTabWindow_Inspect __instance, Rect rect, ref float lineEndWidth)
    {
        if (Find.Selector.SingleSelectedThing is not { } thing || !Supports(thing)) return;
        var place = PaneButton.Next(__instance, rect, ref lineEndWidth);
        Place = UI.GUIToScreenRect(place);
        if (PaneButton.Draw(place, Bug, ReportUi.Tr("Title"), ReportMod.Current.Warns(thing) ? Warning : PaneButton.Idle)) ReportWindow.Open();
    }
}
