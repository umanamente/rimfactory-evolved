using HarmonyLib;
using ModReports;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// A palette in the panel of every machine whose look can change. It opens the looks of this machine.
[StaticConstructorOnStartup]
[HarmonyPatch(typeof(MainTabWindow_Inspect), nameof(MainTabWindow_Inspect.DoInspectPaneButtons))]
internal static class LookButton
{
    private static readonly Texture2D Palette = ContentFinder<Texture2D>.Get("PRFUi/Looks");

    // Where the button was drawn last, in screen coordinates.
    internal static Rect Place { get; private set; }

    // Later than the button for reports, which keeps its place next to the information button.
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(MainTabWindow_Inspect __instance, Rect rect, ref float lineEndWidth)
    {
        if (Find.Selector.SingleSelectedThing is not { } thing || SkinCatalog.LookOf(thing.def) is not { } machine) return;
        var place = PaneButton.Next(__instance, rect, ref lineEndWidth);
        Place = UI.GUIToScreenRect(place);
        if (PaneButton.Draw(place, Palette, "RFE.Looks.Title".Translate(), PaneButton.Idle)) SkinWindow.Open(machine);
    }
}
