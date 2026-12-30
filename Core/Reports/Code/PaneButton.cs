using RimWorld;
using UnityEngine;
using Verse;

namespace ModReports;

/// <summary>Small buttons left of the information button in the panel of the selected object.</summary>
internal static class PaneButton
{
    private const float Size = 24;
    /// <summary>The grey of the information button.</summary>
    internal static readonly Color Idle = new(.89f, .89f, .89f);

    /// <summary>Takes the next free place in the row.</summary>
    internal static Rect Next(MainTabWindow_Inspect pane, Rect rect, ref float lineEndWidth)
    {
        // The game keeps the place of the button "Next" free without counting it.
        float unused = pane.ShouldShowSelectNextInCellButton ? 0 : Size;
        var place = new Rect(rect.width - lineEndWidth - unused - Size, 0, Size, Size);
        lineEndWidth += Size;
        return place;
    }

    internal static bool Draw(Rect place, Texture2D icon, string tip, Color color)
    {
        TooltipHandler.TipRegion(place, tip);
        return Widgets.ButtonImage(place, icon, color);
    }
}
