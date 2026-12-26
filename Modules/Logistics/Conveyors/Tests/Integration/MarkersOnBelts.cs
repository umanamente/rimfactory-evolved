using System.Reflection;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static readonly List<(IntVec3[] Cells, Color Color, int Queue)> markers = [];

    // The graphics card draws a higher render queue later. A belt also writes its depth.
    private void MarkersOnBelts()
    {
        PrepareMap();
        var belts = TransitDisplay.Rubber.renderQueue;
        var harmony = new Harmony("rfe.test.markers");
        var draw = AccessTools.Method(typeof(GenDraw), nameof(GenDraw.DrawFieldEdges),
            [typeof(List<IntVec3>), typeof(Color), typeof(float?), typeof(HashSet<IntVec3>), typeof(int)]);
        harmony.Patch(draw, new HarmonyMethod(typeof(MachineTests).GetMethod(nameof(RecordMarker), BindingFlags.NonPublic | BindingFlags.Static)));
        try
        {
            int x = -18;
            foreach (var name in new[] { "PRF_OldTypeCultivator_Xl", "PRF_TypeTwoAssembler_I", "PRF_DeepQuarry_mkI",
                "PRF_AutoCrafterSimple", "PRF_SimplePuller_I", "PRF_IOPPusher_I" })
            {
                var machine = Place(name, At(x += 6, 0));
                markers.Clear();
                machine.DrawExtraSelectionOverlays();
                if (machine.def.PlaceWorkers != null)
                    foreach (var worker in machine.def.PlaceWorkers)
                        worker.DrawGhost(machine.def, machine.Position, machine.Rotation, Color.white, machine);
                var output = markers.Where(m => m.Cells.Length == 1 && m.Color == Color.yellow).ToList();
                Check(output.Count > 0 && output.All(m => m.Queue > belts),
                    $"The output marker of {name} is drawn after belts ({belts}): {string.Join(" ", output.Select(m => m.Queue))}");
                Check(output.All(m => m.Queue < 2960), $"The output marker of {name} stays below flying drones");
            }
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            markers.Clear();
        }
    }

    private static bool RecordMarker(List<IntVec3> cells, Color color, int renderQueue)
    {
        markers.Add((cells.ToArray(), color, renderQueue));
        return false;
    }
}
