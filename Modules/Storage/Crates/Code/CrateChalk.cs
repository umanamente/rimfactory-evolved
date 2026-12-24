using ProjectRimFactory.Storage.Editables;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

[StaticConstructorOnStartup]
internal static class CrateChalk
{
    private static readonly int Counts = Shader.PropertyToID("_Counts");
    private static readonly int Lid = Shader.PropertyToID("_Lid");
    private static readonly int Numbers = Shader.PropertyToID("_Numbers");
    private static readonly int Marks = Shader.PropertyToID("_Marks");
    private static readonly int Plane = Shader.PropertyToID("_Plane");
    private static readonly int SteelTex = Shader.PropertyToID("_SteelTex");
    private static readonly MaterialPropertyBlock Properties = new();
    private static readonly Material Chalk = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_CrateChalk").Shader)
    {
        mainTexture = ContentFinder<Texture2D>.Get("Storage/CrateChalk")
    };

    // One plane over the static lid. Only the plane is dynamic, including on a paused map.
    internal static void Draw(Building_Crate crate, Vector3 center)
    {
        var def = crate.def;
        var rotation = crate.Rotation;
        var graphic = crate.Graphic;
        var size = def.graphicData.drawSize;
        if (rotation.IsHorizontal && !graphic.ShouldDrawRotated) size = size.Rotated();
        bool mirrored = rotation == Rot4.West && graphic.WestFlipped ||
                        rotation == Rot4.East && graphic.EastFlipped;
        bool large = def.size.z == 2;
        bool steel = crate.ModExtensionCrate.chalkLid == CrateLid.Steel;
        int used = crate.StoredItemsCount, capacity = crate.ModExtensionCrate.limit;
        var layout = new CrateChalkLayout(used, capacity, large, steel, size.x < size.y);
        const float units = CrateChalkLayout.Units;
        float left = layout.NumberX - layout.NumberWidth * .5f;
        float right = layout.NumberX + layout.NumberWidth * .5f;
        float top = layout.NumberY - layout.NumberHeight * .5f;
        float bottom = layout.NumberY + layout.NumberHeight * .5f;
        if (layout.Strokes > 0)
        {
            left = Mathf.Min(left, layout.MarksX - 34f);
            top = Mathf.Min(top, layout.MarksY - 25f);
        }
        float x = (left + right) * .5f, y = (top + bottom) * .5f;
        center.x += x / units;
        center.y += .036f;
        center.z -= y / units;
        var matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3((right - left) / units, 1, (bottom - top) / units));
        // Sample the same plate that Graphic.Print selected for this orientation.
        Properties.SetTexture(SteelTex, steel ? graphic.MatAt(rotation, crate).mainTexture : BaseContent.WhiteTex);
        Properties.SetVector(Counts, new Vector4(used, capacity, layout.UsedDigits, layout.LimitDigits));
        Properties.SetVector(Lid, new Vector4((mirrored ? -1 : 1) / (size.x * units), 1 / (size.y * units), large ? 1 : 0, steel ? 1 : 0));
        Properties.SetVector(Plane, new Vector4(x, y, right - left, bottom - top));
        Properties.SetVector(Numbers, new Vector4(layout.NumberX, layout.NumberY, layout.NumberWidth, layout.NumberHeight));
        Properties.SetVector(Marks, new Vector4(layout.MarksX, layout.MarksY, layout.Strokes, 0));
        Graphics.DrawMesh(MeshPool.plane10, matrix, Chalk, 0, null, 0, Properties);
    }
}
