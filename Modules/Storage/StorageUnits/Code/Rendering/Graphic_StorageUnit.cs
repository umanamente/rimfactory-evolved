using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// Keep the complete sprite for previews and minified buildings. On the map,
// cache the housing and its raised antenna as separate depth-writing planes.
public sealed class Graphic_StorageUnit : Graphic_Single
{
    private Graphic body;
    private Graphic antenna;

    public override void Init(GraphicRequest req)
    {
        base.Init(req);
        body = GraphicDatabase.Get<Graphic_Single>(path + "_Body", req.shader,
            drawSize, req.color, req.colorTwo, data);
        antenna = GraphicDatabase.Get<Graphic_Single>(path + "_Antenna", req.shader,
            new Vector2(drawSize.x * .4f, drawSize.y * .25f), req.color, req.colorTwo);
    }

    public override void TryInsertIntoAtlas(TextureAtlasGroup groupKey)
    {
        base.TryInsertIntoAtlas(groupKey);
        body.TryInsertIntoAtlas(groupKey);
        antenna.TryInsertIntoAtlas(groupKey);
    }

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo)
    {
        if (newShader != Shader) return base.GetColoredVersion(newShader, newColor, newColorTwo);
        return GraphicDatabase.Get<Graphic_StorageUnit>(path, newShader,
            drawSize, newColor, newColorTwo, data);
    }

    public override void Print(SectionLayer layer, Thing thing, float extraRotation)
    {
        if (!thing.Spawned || thing.TryGetComp<CompStorageDisplay>() == null)
        {
            base.Print(layer, thing, extraRotation);
            return;
        }

        body.Print(layer, thing, extraRotation);

        // Match the antenna crop in StorageUnits.cjs. Its depth is midway between
        // PawnUnused (used by wall attachments) and PawnState (status overlays).
        float angle = AngleFromRot(thing.Rotation) + extraRotation;
        Vector3 center = thing.TrueCenter() + DrawOffset(thing.Rotation)
            + Quaternion.AngleAxis(angle, Vector3.up) * new Vector3(0, 0, drawSize.y * .375f);
        center.y = AltitudeLayer.PawnUnused.AltitudeFor(5);

        TryGetTextureAtlasReplacementInfo(antenna.MatSingle, thing.def.category.ToAtlasGroup(),
            false, vertexColors: true, out var material, out var uvs, out var color);
        Printer_Plane.PrintPlane(layer, center, antenna.drawSize, material, angle,
            uvs: uvs, colors: [color, color, color, color], topVerticesAltitudeBias: 0f);
    }
}
