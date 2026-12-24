using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    // Places inside the panel, measured from its corner.
    private const float PanelSide = 16, TileWidth = 446 / 3f - 4, ChipHeight = 221;

    private IEnumerable<int> Batches()
    {
        var arm = Place<Building_ItemPuller>("PRF_SimplePuller_II", 13, -6);
        var other = Place<Building_ItemPuller>("PRF_SimplePuller_II", 15, -6);
        Put(ThingDefOf.Steel, 60, arm.Position + IntVec3.South);
        Select(arm);
        yield return 6;
        Command("ArmSettingsCommand");
        yield return 6;
        var panel = Panel("ArmSettingsWindow");
        Check("arm", panel != null && OnScreen(panel.windowRect), $"Arm settings {panel?.windowRect}");
        Shot("arm", panel.windowRect);
        yield return 5;

        // Two clicks and two digits are enough to keep 33 items at the output.
        Click(panel.windowRect.position + new Vector2(411, 22));
        Tile(1);
        yield return 5;
        Click(panel.windowRect.position + Number("RFE_ArmSettings_KeepText"));
        yield return 5;
        Results.Clear();
        Key(KeyCode.None,'3'); Key(KeyCode.Alpha3); Key(KeyCode.None,'3'); Key(KeyCode.Alpha3);
        yield return 5;
        Check("arm-number", State(arm, "Rule").Contains("KeepStocked, Keep = 33") && State(arm, "ExtractionEnabled") == "True" &&
            Results.All(r => r.Before == r.After), State(arm, "Rule") + ", speed " + string.Join(",", Results));
        Key(KeyCode.Return,'\n');
        yield return 4;
        // A new Mk.II arm allows nothing.
        Shot("arm-filter", panel.windowRect);
        yield return 5;
        arm.settings.filter.SetAllowAll(null);
        Advance(400);
        yield return 4;
        var delivered = arm.OutputCell().GetFirstItem(Map);
        Check("arm-keep", delivered?.stackCount == 33 && !UnityStubs.Internal.TextFocus.CapturesText, $"{delivered}");
        Shot("arm-keep", panel.windowRect);
        yield return 5;

        Tile(2);
        yield return 5;
        Click(panel.windowRect.position + new Vector2(PanelSide + 10, ChipHeight));
        yield return 5;
        Check("arm-batches", State(arm, "Rule").Contains("Batches, Keep = 33, Batch = 1,"), State(arm, "Rule"));
        Shot("arm-batches", panel.windowRect);
        yield return 5;

        Select(arm);
        Find.Selector.Select(other, false, false);
        yield return 6;
        Check("arm-closed", Panel("ArmSettingsWindow") == null, "Another selection closes the window");
        Command("ArmSettingsCommand");
        yield return 6;
        panel = Panel("ArmSettingsWindow");
        Shot("arm-group", panel.windowRect);
        yield return 5;
        panel.Close(false);

        var belts = new[] { -10, -9, -8 }.Select(z => Place<Building_BeltConveyor>("PRF_Conveyor_Simple_I", 13, z)).ToArray();
        Select(belts[1]);
        yield return 6;
        Command("BatchCommand");
        yield return 6;
        panel = Panel("BatchWindow");
        Check("batch", panel != null && OnScreen(panel.windowRect), $"Batch {panel?.windowRect}");
        Shot("batch", panel.windowRect);
        yield return 5;
        Tile(1);
        yield return 5;
        belts[0].AcceptsThing(Load(ThingDefOf.Steel, 12));
        Advance(150);
        yield return 5;
        Check("batch-collect", State(belts[1], "Collecting") == "True" && belts[1].Carrying()?.stackCount == 12,
            State(belts[1], "Batch") + ", " + belts[1].Carrying());
        Shot("batch-collect", panel.windowRect);
        yield return 5;
        Tile(2);
        yield return 5;
        Check("batch-fill", State(belts[1], "Batch").Contains("FillStack"), State(belts[1], "Batch"));
        Shot("batch-fill", panel.windowRect);
        yield return 5;
        Tile(1);
        yield return 4;
        panel.Close(false);
        Find.CameraDriver.SetRootPosAndSize(P(13, -8).ToVector3Shifted(), 8);
        yield return 12;
        Shot("batch-map");
        yield return 5;
        Camera();

        Select(belts[0]);
        foreach (var belt in belts.Skip(1)) Find.Selector.Select(belt, false, false);
        yield return 6;
        Command("BatchCommand");
        yield return 6;
        panel = Panel("BatchWindow");
        Tile(1);
        yield return 5;
        Shot("batch-line", panel.windowRect);
        yield return 5;
        panel.Close(false);

        void Tile(int index) =>
            Click(panel.windowRect.position + new Vector2(PanelSide + index * (TileWidth + 6) + TileWidth / 2, 103));

        // The translation decides where the number stands.
        Vector2 Number(string key)
        {
            string text = key.Translate().ToString();
            int at = text.IndexOf("{0}", StringComparison.Ordinal);
            float before = Text.CalcSize(text[..at].TrimEnd()).x, after = Text.CalcSize(text[(at + 3)..].TrimStart()).x;
            float scale = Mathf.Min(1, (446 - 134 - 16) / (before + after));
            return new Vector2(PanelSide + (before > 0 ? before * scale + 8 : 0) + 67, 181);
        }

        static string State(Building machine, string property) =>
            AccessTools.Property(machine.GetType(), property).GetValue(machine).ToString();

        static Thing Load(ThingDef def, int count)
        {
            var item = ThingMaker.MakeThing(def);
            item.stackCount = count;
            return item;
        }

        static void Put(ThingDef def, int count, IntVec3 cell) => GenSpawn.Spawn(Load(def, count), cell, Map);
    }
}
