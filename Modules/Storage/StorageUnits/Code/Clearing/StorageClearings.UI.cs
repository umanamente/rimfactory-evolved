using ProjectRimFactory.Common;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

internal sealed partial class StorageClearings
{
    internal void Update()
    {
        if (storages.Count > 0 && ClearingCard.Current is { } card && card.Clearing.Building.MapHeld == map) card.MapUpdate();
    }

    /// <summary>Draws the signs. A sign opens the card under the mouse, and a click keeps the card open.</summary>
    internal void OnGUI()
    {
        if (storages.Count == 0 || Find.UIRoot.screenshotMode.FiltersCurrentEvent) return;
        var type = Event.current.type;
        if (type is not (EventType.Repaint or EventType.MouseDown)) return;
        var view = Find.CameraDriver.CurrentViewRect.ExpandedBy(3);
        for (int i = 0; i < storages.Count; i++)
        {
            var clearing = storages[i];
            var building = clearing.Building;
            if (!view.Contains(building.Position) || !clearing.Holds || building.Position.Fogged(map)) continue;
            var sign = MachineOverlay.Sign(building);
            if (type == EventType.Repaint)
            {
                // A gentle pulse. The sign has to stay readable at its darkest.
                float brightness = .55f + SignalPanel.Brightness(SignalMode.Pulse, System.Environment.TickCount64, building.thingIDNumber) / 2;
                MachineOverlay.DrawSign(sign, clearing.Mode == ClearingMode.Wait ? SignalArt.Pause : SignalArt.Unload,
                    SignalArt.Attention, brightness);
            }
            if (!Mouse.IsOver(sign) || Find.Targeter.IsTargeting || Find.DesignatorManager.SelectedDesignator != null) continue;
            if (type == EventType.Repaint) ClearingCard.Show(clearing, pin: false);
            else if (Event.current.button == 0)
            {
                ClearingCard.Show(clearing, pin: true);
                // The click must not select the building behind the sign.
                Event.current.Use();
            }
        }
    }
}
