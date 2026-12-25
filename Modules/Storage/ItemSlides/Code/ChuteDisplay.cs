using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// Visual state only. Storage and the receiver remain the sole owners of their stacks.
internal struct ChuteDisplay
{
    private int lastTip;
    private bool tipping;
    private MaterialPropertyBlock properties;
    private int shownId, shownCount, facing;

    internal void Delivered(Thing item, Rot4 direction, IPRF_Building receiver)
    {
        int tick = Find.TickManager.TicksGame;
        // Coalesce a burst of merges into one stroke, even if it empties four slots.
        if (!tipping || (uint)(tick - lastTip) >= 16)
        {
            lastTip = tick;
            tipping = true;
        }

        // Do not pull a pre-existing belt stack back to the chute on a merge.
        if (!item.Destroyed && receiver is Building_BeltConveyor belt && belt.Carrying() == item)
            belt.Transit?.FromChute(item, direction, tick);
    }

    internal ChuteView View(Building_Crate owner)
    {
        float age = tipping ? Find.TickManager.TicksGame - lastTip : 16;
        // Matches RFE_ChuteMotion.glsl. The next stack shows as the empty tray returns.
        float tilt = Mathf.SmoothStep(0, 1, age / 6) * (1 - Mathf.SmoothStep(0, 1, (age - 8) / 8));
        var item = age >= 10 && owner.StoredItemsCount > 0 ? owner.StoredItems[0] : null;
        return new() { Item = item is { Destroyed: false } ? item : null, Tilt = tilt };
    }

    internal bool Draw(Building_Crate owner, Vector3 center)
    {
        var item = owner.StoredItemsCount > 0 ? owner.StoredItems[0] : null;
        if (item?.Destroyed == true) item = null;
        if (tipping && (uint)(Find.TickManager.TicksGame - lastTip) >= 16) tipping = false;
        if (!tipping && item == null) return false;

        TransitDisplay.PublishClock();
        int direction = owner.Rotation.AsInt;
        int id = item?.thingIDNumber ?? 0, count = item?.stackCount ?? 0;
        if (properties == null || shownId != id || shownCount != count || facing != direction)
        {
            properties ??= new MaterialPropertyBlock();
            shownId = id;
            shownCount = count;
            facing = direction;
            SetCargo(item);
        }
        properties.SetVector(Parts.Stroke, tipping ? TransitDisplay.Start(lastTip, direction, 1) :
            new Vector4(0, direction, 0, 0));
        center.y = AltitudeLayer.BuildingOnTop.AltitudeFor(1);
        Graphics.DrawMesh(Parts.Mesh, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
            Parts.Material, 0, null, 0, properties);
        return true;
    }

    private void SetCargo(Thing item)
    {
        var sprite = item == null ? default : PortSprite.Capture(item);
        var mat = sprite.Material;
        bool simple = mat != null && (mat.shader == ShaderDatabase.Cutout || mat.shader == ShaderDatabase.Transparent)
            && mat.mainTextureOffset == Vector2.zero && mat.mainTextureScale == Vector2.one;
        var texture = simple ? mat.mainTexture : item?.def.uiIcon;
        bool visible = texture != null && texture != BaseContent.BadTex;
        var size = simple ? sprite.Size : Vector2.one;
        size *= .75f / Mathf.Max(.01f, Mathf.Max(size.x, size.y));
        properties.SetTexture(Parts.Item, visible ? texture : BaseContent.WhiteTex);
        properties.SetVector(Parts.Shape, new Vector4(simple && sprite.Flip ? -size.x : size.x,
            size.y, simple ? sprite.Turns : 0, visible ? 1 : 0));
        properties.SetColor(Parts.Tint, simple ? mat.color : item?.def.uiIconColor ?? Color.white);
    }

    private static class Parts
    {
        internal static readonly int Stroke = Shader.PropertyToID("_ChuteStroke");
        internal static readonly int Item = Shader.PropertyToID("_ChuteItem");
        internal static readonly int Shape = Shader.PropertyToID("_ChuteShape");
        internal static readonly int Tint = Shader.PropertyToID("_ChuteTint");
        internal static readonly Material Material = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Chute").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Storage/ChuteParts")
        };
        internal static readonly Mesh Mesh = MakeMesh();

        // In draw order: base, support, pan, waiting stack, front lip, stationary hinge.
        private static Mesh MakeMesh()
        {
            var vertices = new Vector3[24];
            var indices = new int[36];
            for (int i = 0; i < 6; i++)
            {
                int p = 4 * i, t = 6 * i;
                vertices[p] = new(-.5f, i, -.5f);
                vertices[p + 1] = new(.5f, i, -.5f);
                vertices[p + 2] = new(-.5f, i, .5f);
                vertices[p + 3] = new(.5f, i, .5f);
                indices[t] = indices[t + 3] = p;
                indices[t + 1] = p + 2;
                indices[t + 2] = indices[t + 4] = p + 3;
                indices[t + 5] = p + 1;
            }
            var mesh = new Mesh { name = "RFE tipping chute" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1.6f, 1, 1.6f));
            return mesh;
        }
    }
}
