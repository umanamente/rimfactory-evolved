using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

/// <summary>Marks the input and output cells of a selected machine, above any belt in them.</summary>
internal static class CellMarker
{
    // Belts and chutes draw at 2901 and write their depth. The game draws its own
    // markers at 2900, so a belt would cover them. Flying drones stay above at 2960.
    private const int RenderQueue = 2950;

    internal static void Draw(List<IntVec3> cells, Color color) =>
        GenDraw.DrawFieldEdges(cells, color, renderQueue: RenderQueue);
}
