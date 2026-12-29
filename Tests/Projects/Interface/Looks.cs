using HarmonyLib;
using ModReports;
using ProjectRimFactory.Skins;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private IEnumerable<int> Looks()
    {
        Select(cooker);
        yield return 4;
        var button = LookButton.Place;
        var pane = Find.MainTabsRoot.OpenTab.TabWindow.windowRect;
        Check("look-button", pane.Contains(button.min) && pane.Contains(button.max) && button.xMax <= ReportButton.Place.x + .1f,
            $"{button} left of {ReportButton.Place} in {pane}");
        Shot("look-button", pane);
        yield return 4;
        Click(button.center);
        for (int i = 0; i < 60 && Panel("SkinWindow") == null; i++) yield return 1;
        yield return 8;
        var window = Panel("SkinWindow");
        var selected = window == null ? null : (MachineLookDef)AccessTools.Field(typeof(SkinWindow), "selected").GetValue(window);
        Check("look-window", window != null && OnScreen(window.windowRect) && selected?.machines.Contains(cooker.def.defName) == true,
            $"{selected?.defName} for {cooker.def.defName}");
        if (window == null) yield break;
        Shot("look-window", window.windowRect);
        yield return 5;
        window.Close(false);
    }
}
