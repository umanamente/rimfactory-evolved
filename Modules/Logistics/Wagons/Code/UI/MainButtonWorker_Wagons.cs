using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

/// <summary>
/// The button in the bottom bar that shows all wagons, for a player who cannot find one on the map.
/// It is there only while the map has a wagon.
/// </summary>
[StaticConstructorOnStartup]
internal sealed class MainButtonWorker_Wagons : MainButtonWorker
{
    static MainButtonWorker_Wagons() => WagonDefs.RFE_Wagons.hotKey = WagonDefs.RFE_WagonsKey;

    private static int Count => Find.CurrentMap?.GetComponent<WagonFleet>()?.Count ?? 0;
    public override bool Visible => base.Visible && Count > 0;
    // The key works without the button, so it needs the same check.
    public override bool Disabled => base.Disabled || !Visible;

    /// <summary>The icon with the number of wagons next to it.</summary>
    public override void DoButton(Rect rect)
    {
        if (Disabled) { base.DoButton(rect); return; }
        if (Widgets.ButtonTextSubtle(rect, "", mouseoverSound: SoundDefOf.Mouseover_Category)) InterfaceTryActivate();
        var (font, anchor, wrap) = (Text.Font, Text.Anchor, Text.WordWrap);
        (Text.Font, Text.Anchor, Text.WordWrap) = (GameFont.Small, TextAnchor.MiddleLeft, false);
        string count = Count.ToStringCached();
        float number = Text.CalcSize(count).x, size = Mathf.Min(32, rect.width - number - 10);
        // Like the other icons of the bar, this one moves a little under the mouse.
        var start = new Vector2(rect.center.x - (size + 4 + number) / 2, rect.center.y);
        if (Mouse.IsOver(rect)) start += new Vector2(2, -2);
        GUI.DrawTexture(new Rect(start.x, start.y - size / 2, size, size), def.Icon);
        Widgets.Label(new Rect(start.x + size + 4, rect.y + start.y - rect.center.y, number + 4, rect.height), count);
        (Text.Font, Text.Anchor, Text.WordWrap) = (font, anchor, wrap);
        TooltipHandler.TipRegion(rect, def.LabelCap.Colorize(ColorLibrary.Yellow) + "\n\n" + def.description);
    }

    public override void Activate()
    {
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);
        if (WorldRendererUtility.WorldSelected) Find.World.renderer.wantedMode = WorldRenderMode.None;
        WagonWindow.ToggleFleet();
    }
}
