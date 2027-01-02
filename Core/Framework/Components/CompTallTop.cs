using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

/// <summary>
/// Some sprites are taller than their building and reach into the cells behind it. The game draws such a top in front
/// of a printed neighbor, but not in front of belts, ports and displays, which lie a little higher than the map mesh.
/// This prints the top a second time above them, still below items and pawns.
/// </summary>
public sealed class CompTallTop : ThingComp
{
    public override void PostPrintOnto(SectionLayer layer) => TallTop.Print(layer, parent, parent.Graphic);
}

internal static class TallTop
{
    internal const float Seam = SpriteRows.Seam;
    internal static float Altitude => AltitudeLayer.Item.AltitudeFor(-1f);

    internal static void Print(SectionLayer layer, Thing thing, Graphic graphic)
    {
        var side = thing.Rotation;
        // A turned sprite does not stand upright, so its upper edge is not a top.
        if (layer is not SectionLayer_ThingsGeneral || !thing.Spawned || graphic.ShouldDrawRotated && side != Rot4.North) return;

        var size = side.IsHorizontal ? graphic.drawSize.Rotated() : graphic.drawSize;
        var center = thing.TrueCenter() + graphic.DrawOffset(side);
        float share = SpriteRows.Share(center.z, size.y, thing.OccupiedRect().maxZ + 1);
        if (share <= 0) return;

        bool flip = side == Rot4.West && graphic.WestFlipped || side == Rot4.East && graphic.EastFlipped;
        Graphic.TryGetTextureAtlasReplacementInfo(graphic.MatAt(side, thing), thing.def.category.ToAtlasGroup(), flip,
            vertexColors: true, out var material, out var uvs, out var color);
        uvs ??= flip ? [new(1, 0), new(1, 1), new(0, 1), new(0, 0)] : [new(0, 0), new(0, 1), new(1, 1), new(1, 0)];
        // The corners run from the lower left clockwise. Only the lower two move up.
        Vector2[] top = [Vector2.Lerp(uvs[1], uvs[0], share), uvs[1], uvs[2], Vector2.Lerp(uvs[2], uvs[3], share)];

        center.z += size.y * (1 - share) / 2;
        center.y = Altitude;
        Printer_Plane.PrintPlane(layer, center, new Vector2(size.x, size.y * share), material, uvs: top,
            colors: [color, color, color, color], topVerticesAltitudeBias: 0f);
    }
}
