using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// Resolve the actual stack graphic while it still exists, before a merge can destroy it.
internal readonly record struct PortSprite(Material Material, Vector2 Size = default,
    Vector3 Offset = default, int Turns = 0, bool Flip = false)
{
    private static readonly ConditionalWeakTable<Texture2D, Dictionary<(Vector2, Vector2), PortSilhouette>> Bounds = new();

    internal static PortSprite Capture(Thing item)
    {
        // Corpses are drawn by the inner pawn. Their item graphic is RimWorld's red cross.
        if (item is Corpse) return default;
        Graphic graphic = item.Graphic;
        if (graphic == null || graphic == BaseContent.BadGraphic) return default;
        Rot4 rot = item.Rotation;
        var material = graphic.MatAt(rot, item) ?? graphic.MatSingleFor(item);
        if (material.NullOrBad() || material.mainTexture == null || material.mainTexture == BaseContent.BadTex)
            return default;
        Vector2 size = graphic.drawSize;
        if (!(size.x > 0 && size.y > 0 && float.IsFinite(size.x + size.y))) size = Vector2.one;
        bool rotated = graphic.ShouldDrawRotated;
        int turns = rotated ? Mathf.RoundToInt((rot.AsAngle + graphic.DrawRotatedExtraAngleOffset) / 90f) & 3 : 0;
        bool flip = (rot == Rot4.West && graphic.WestFlipped) || (rot == Rot4.East && graphic.EastFlipped);
        if (rotated && flip) turns = (turns + 2) & 3;
        if (rotated ? (turns & 1) != 0 : rot.IsHorizontal) size = new(size.y, size.x);
        return new(material, size, graphic.DrawOffset(rot), turns, !rotated && flip);
    }

    internal PortSilhouette Silhouette()
    {
        if (Material.mainTexture is not Texture2D texture) return PortSilhouette.Full;
        var entries = Bounds.GetOrCreateValue(texture);
        var offset = Material.mainTextureOffset;
        var scale = Material.mainTextureScale;
        if (!entries.TryGetValue((offset, scale), out var box))
        {
            box = Read(texture, offset, scale);
            entries.Add((offset, scale), box);
        }
        return box.Orient(Turns, Flip);
    }

    private static PortSilhouette Read(Texture2D texture, Vector2 offset, Vector2 scale)
    {
        try
        {
            int mip = 0, w = texture.width, h = texture.height;
            while (Math.Max(w, h) > 512 && mip + 1 < texture.mipmapCount)
            {
                w = Math.Max(1, w / 2);
                h = Math.Max(1, h / 2);
                ++mip;
            }
            if ((long)w * h > 4096 * 4096) return PortSilhouette.Full;
            var pixels = TexturePixels.Read(texture, mip, out bool topDown);
            return PortSilhouette.Measure(pixels, w, h, offset.x, offset.y, scale.x, scale.y, topDown);
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            // Some mod graphics have no CPU pixels. Fit their declared draw size instead.
            return PortSilhouette.Full;
        }
    }

    internal Vector2 UV(float u, float v)
    {
        if (Flip) u = 1f - u;
        for (int i = 0; i < Turns; ++i) (u, v) = (1f - v, u);
        return new(u, v);
    }
}

[StaticConstructorOnStartup]
internal sealed class PortCargoDisplay(PortCooling cooling = null)
{
    private static Material Light(string path) =>
        MaterialPool.MatFrom(path, DefDatabase<ShaderTypeDef>.GetNamed("RFE_PortMist").Shader);

    private static readonly Material ChestLight = Light("Storage/PortCold");
    private static readonly Material Glass = MaterialPool.MatFrom("Storage/PortGlass", ShaderDatabase.Transparent);
    private static readonly Material InMark = MaterialPool.MatFrom("Storage/PortInMark", ShaderDatabase.Cutout);
    private static readonly Material OutMark = MaterialPool.MatFrom("Storage/PortOutMark", ShaderDatabase.Cutout);
    private static readonly Material Intake = Light("Storage/PortIntake");
    private static readonly Material Outlet = Light("Storage/PortOutlet");
    private static readonly MaterialPropertyBlock Lamp = new();
    private static readonly int LampPhase = Shader.PropertyToID("_MistPhase");
    private static readonly int Tint = Shader.PropertyToID("_Color");
    private const int Bands = 32;
    private static readonly int[] Indices = BuildIndices(Bands);
    private static readonly Vector3[] Points = new Vector3[2 * (Bands + 1)];
    private static readonly Vector2[] UVs = new Vector2[Points.Length];

    private static readonly Mesh Strip = BuildStrip(Bands);
    private static readonly Mesh Flat = BuildStrip(1);
    private static readonly Mesh[] Resting = new Mesh[8];
    private static readonly Material Cutout = Surface("RFE_PortCargo");
    private static readonly Material Transparent = Surface("RFE_PortCargoTransparent");
    private static readonly MaterialPropertyBlock Cargo = new();
    private static readonly int CargoTexture = Shader.PropertyToID("_PortTexture");
    private static readonly int CargoTint = Shader.PropertyToID("_PortTint");
    private static readonly int Shape = Shader.PropertyToID("_PortShape");
    private static readonly int Clip = Shader.PropertyToID("_PortClip");
    private static readonly int Sprite = Shader.PropertyToID("_PortSprite");

    private PortMotion motion;
    private PortSilhouette bounds;
    private Material surface;
    private int lampTick = -1, lastFrame = -1;
    private float phase;
    private Mesh mesh;
    private PortSprite lastSprite;

    internal void Release()
    {
        if (mesh != null) UnityEngine.Object.Destroy(mesh);
    }

    internal void Draw(Vector3 center, PortTransfer transfer, Thing item, PortSprite sprite)
    {
        bool powered = transfer.Powered, chest = cooling != null;
        int frame = Frame(transfer);
        var lamp = center;
        center.y += 2 * Altitudes.AltInc;
        DrawLights(lamp, center, transfer);

        // At rest RimWorld draws the real stack. Only the optional frost needs a quad.
        bool resting = frame < 0 && transfer.Occupied && powered && cooling?.Frost == true;
        if (resting)
        {
            DrawRestingFrost(center, PortSprite.Capture(item));
            return;
        }
        if (frame <= 0 || sprite.Material == null) return;
        if (frame != lastFrame || sprite != lastSprite)
        {
            // Other mods can change an atlas offset or shader in place between ticks.
            surface = SurfaceFor(sprite.Material);
            bounds = sprite.Silhouette();
            if (surface == null)
            {
                motion = new PortMotion(frame, bounds, sprite.Size.x, sprite.Size.y,
                    sprite.Offset.x, sprite.Offset.z, chest);
                if (motion.Visible) UpdateNativeMesh(sprite);
            }
            lastFrame = frame;
            lastSprite = sprite;
        }
        center.y += Altitudes.AltInc;
        if (surface == null && !motion.Visible) return;
        if (surface != null)
        {
            Cargo.SetVector(Shape, new Vector4(sprite.Size.x, sprite.Size.y, sprite.Offset.x, sprite.Offset.z));
            Cargo.SetVector(Clip, new Vector4(bounds.Width, bounds.CenterX, bounds.Top, chest ? 1 : 0));
            DrawStrip(center, surface, sprite.Material, sprite.Material.color);
        }
        else Graphics.DrawMesh(mesh, center, Quaternion.identity, sprite.Material, 0);
        if (chest && powered && cooling.Frost)
        {
            float opacity = surface == null ? cooling.FrostOpacity(frame) : cooling.FrostAmount * .01f;
            if (opacity <= 0 || PortCoolingDisplay.FrostLayer(sprite) is not { } frost) return;
            center.y = AltitudeLayer.ItemImportant.AltitudeFor(6);
            var tint = new Color(1, 1, 1, opacity);
            if (surface != null) DrawStrip(center, Transparent, frost, tint, true);
            else
            {
                Lamp.SetColor(Tint, tint);
                Graphics.DrawMesh(mesh, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one), frost, 0, null, 0, Lamp);
            }
        }
    }

    private static int Frame(PortTransfer transfer) => transfer.Moving ? PortMotion.Frame(transfer.Age, transfer.Intake) : -1;

    internal void DrawLights(Vector3 opening, Vector3 rim, PortTransfer transfer)
    {
        var (age, intake, powered, occupied, _) = transfer;
        bool chest = cooling != null;
        if (!chest || powered)
            DrawLamp(chest ? ChestLight : intake ? Intake : Outlet, opening, powered && !occupied, Frame(transfer));
        Graphics.DrawMesh(MeshPool.plane10, rim, Quaternion.identity, chest ? Glass : intake ? InMark : OutMark, 0);
        if (!chest || !powered || !cooling.Mist) return;
        if (transfer.MatchesMode) PortCoolingDisplay.DrawMist(cooling, rim, age, intake);
        PortCoolingDisplay.DrawRestingMist(rim, cooling, transfer);
    }

    // At rest the aperture is completely open. All ports can share the eight UV orientations.
    private void DrawRestingFrost(Vector3 center, PortSprite sprite)
    {
        float opacity = cooling.FrostOpacity(PortMotion.Duration);
        if (opacity <= 0 || sprite.Material == null || PortCoolingDisplay.FrostLayer(sprite) is not { } frost) return;
        int orientation = (sprite.Turns & 3) + (sprite.Flip ? 4 : 0);
        var quad = Resting[orientation];
        if (quad == null)
        {
            quad = Resting[orientation] = new Mesh { name = "RFE resting frost" };
            quad.SetVertices(new Vector3[] { new(-.5f, 0, -.5f), new(.5f, 0, -.5f), new(-.5f, 0, .5f), new(.5f, 0, .5f) });
            quad.SetUVs(0, new[] { sprite.UV(0, 0), sprite.UV(1, 0), sprite.UV(0, 1), sprite.UV(1, 1) });
            quad.SetTriangles(new[] { 0, 2, 3, 0, 3, 1 }, 0);
        }
        center += sprite.Offset;
        center.y = AltitudeLayer.ItemImportant.AltitudeFor(6);
        var scale = new Vector3(sprite.Size.x, 1, sprite.Size.y);
        Lamp.SetColor(Tint, new Color(1, 1, 1, opacity));
        Graphics.DrawMesh(quad, Matrix4x4.TRS(center, Quaternion.identity, scale), frost, 0, null, 0, Lamp);
    }

    private void DrawLamp(Material material, Vector3 center, bool lit, int frame)
    {
        int now = Find.TickManager.TicksGame;
        float target = lit ? 1f : 0f;
        if (frame >= 0) phase = Mathf.Clamp01(1f - frame / (float)PortMotion.Travel);
        else if (lampTick < 0 || now < lampTick) phase = target;
        else phase = Mathf.MoveTowards(phase, target, (now - lampTick) / (float)PortMotion.Travel);
        lampTick = now;
        if (phase <= 0f && cooling == null) return;
        Lamp.SetVector(LampPhase, new Vector4(phase, cooling == null ? 0f : .32f, 0, 2));
        center.y += Altitudes.AltInc;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
            material, 0, null, 0, Lamp);
    }

    private static Material Surface(string name) =>
        new(DefDatabase<ShaderTypeDef>.GetNamed(name).Shader);

    private static Material SurfaceFor(Material material)
    {
        if (material.mainTexture is not Texture2D || material.renderQueue != 2900 ||
            material.mainTextureScale != Vector2.one || material.mainTextureOffset != Vector2.zero) return null;
        if (material.shader == ShaderDatabase.Cutout) return Cutout;
        return material.shader == ShaderDatabase.Transparent ? Transparent : null;
    }

    private static Mesh BuildStrip(int bands)
    {
        var strip = new Mesh { name = "RFE shared port rows" };
        var vertices = new Vector3[2 * (bands + 1)];
        for (int i = 0; i <= bands; i++)
        {
            vertices[2 * i] = new Vector3(0, 0, i / (float)bands);
            vertices[2 * i + 1] = new Vector3(1, 0, i / (float)bands);
        }
        strip.SetVertices(vertices);
        strip.SetTriangles(bands == Bands ? Indices : BuildIndices(bands), 0);
        strip.bounds = new Bounds(Vector3.zero, new Vector3(24f, 1f, 24f));
        return strip;
    }

    private void DrawStrip(Vector3 center, Material material, Material layer, Color tint, bool frost = false)
    {
        Cargo.SetTexture(CargoTexture, layer.mainTexture);
        Cargo.SetColor(CargoTint, tint);
        Cargo.SetVector(Sprite, new Vector4(lastSprite.Turns, lastSprite.Flip ? 1 : 0, material == Cutout ? .5f : 0f, frost ? -lastFrame : lastFrame));
        Graphics.DrawMesh(lastFrame >= PortMotion.Travel ? Flat : Strip, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one), material, 0, null, 0, Cargo);
    }

    // Keep the item's own shader, atlas region and material parameters for custom graphics.
    private void UpdateNativeMesh(PortSprite sprite)
    {
        for (int i = 0; i <= Bands; ++i)
        {
            var row = motion.Row(i / (float)Bands);
            int j = i * 2;
            Points[j] = new(row.Left, 0, row.Z);
            Points[j + 1] = new(row.Right, 0, row.Z);
            UVs[j] = sprite.UV(row.U0, row.V);
            UVs[j + 1] = sprite.UV(row.U1, row.V);
        }
        bool first = mesh == null;
        if (first) mesh = new Mesh { name = "RFE port cargo" };
        mesh.SetVertices(Points);
        mesh.SetUVs(0, UVs);
        if (first) mesh.SetTriangles(Indices, 0);
        else mesh.RecalculateBounds();
    }

    private static int[] BuildIndices(int bands)
    {
        var indices = new int[bands * 6];
        for (int i = 0; i < bands; ++i)
        {
            int j = 2 * i, k = 6 * i;
            indices[k] = j; indices[k + 1] = j + 2; indices[k + 2] = j + 3;
            indices[k + 3] = j; indices[k + 4] = j + 3; indices[k + 5] = j + 1;
        }
        return indices;
    }
}
