using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;
using Waylith.Rendering.Compute;

namespace ProjectRimFactory.Storage;

[StaticConstructorOnStartup]
internal static class PortCoolingDisplay
{
    private readonly record struct SpriteKey(Texture2D Texture, Vector2 Offset, Vector2 Scale);
    private sealed class Mask(Material material)
    {
        internal readonly Material Material = material;
        internal int LastUsed;
    }

    private static ComputeKernel frostKernel;
    private static readonly Dictionary<SpriteKey, Mask> Masks = new();
    private static readonly MaterialPropertyBlock MistData = new();
    private static readonly int Phase = Shader.PropertyToID("_MistPhase");
    private static readonly Mesh Wisps = BuildWisps();
    private static Material vapor;
    private static readonly Material Billows = MaterialPool.MatFrom("Storage/PortBillows",
        DefDatabase<ShaderTypeDef>.GetNamed("RFE_PortMist").Shader);

    static PortCoolingDisplay()
    {
        // Compile during loading so a newly stocked chest never blocks on shader compilation.
        if (GenCommandLine.CommandLineArgPassed("headless")) return;
        try
        {
            frostKernel = ComputeKernelCache.Load(IcePattern.Kernel, "main",
                [new ComputeBinding(0, ComputeBindingType.CombinedImageSampler),
                 new ComputeBinding(1, ComputeBindingType.StorageImage)], 0);
        }
        catch (Exception ex)
        {
            Log.Warning($"[RimFactory Evolved] Falling back to CPU frost masks. {ex}");
        }
    }

    private static Material CreateLayer(Color32[] pixels, int width, int height, Shader shader = null)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return new Material(shader ?? ShaderDatabase.Transparent) { mainTexture = texture };
    }

    // A large visible collection can exceed the budget. Retire old images gradually
    // even after the camera leaves the ports and no new masks are requested.
    internal static void TrimMasks()
    {
        const int capacity = 128;
        if (Masks.Count <= capacity) return;
        int frame = Time.frameCount;
        if ((frame & 3) != 0) return;
        int budget = Math.Min(8, Masks.Count - capacity);
        foreach (var (key, mask) in Masks)
        {
            if (frame - mask.LastUsed <= 2) continue;
            Masks.Remove(key);
            if (mask.Material != null)
            {
                if (mask.Material.mainTexture is RenderTexture image)
                {
                    ComputeDispatchQueue.CancelPending(image);
                    image.Release();
                }
                else UnityEngine.Object.Destroy(mask.Material.mainTexture);
                UnityEngine.Object.Destroy(mask.Material);
            }
            if (--budget == 0) break;
        }
    }

    private static Material FrostLayer(SpriteKey key)
    {
        if (Masks.TryGetValue(key, out var cached))
        {
            cached.LastUsed = Time.frameCount;
            return cached.Material;
        }

        Material material = null;
        try
        {
            material = MakeFrost(key);
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            // A mod can supply a GPU-only texture. Its transfer and mist still work.
        }
        Masks[key] = new Mask(material) { LastUsed = Time.frameCount };
        return material;
    }

    // Whole sprites up to 128 pixels fit the compute kernel's shared row masks.
    // Larger, cropped and reflected sources keep the mip-aware CPU path.
    private static Material ComputeFrost(Texture2D texture)
    {
        RenderTexture image = null;
        try
        {
            if (!texture.EnsureGpuResident() || texture.GpuTexture == null) return null;
            image = new RenderTexture(texture.width, texture.height, 0, RenderTextureFormat.ARGB32)
            {
                enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (!image.Create() || image.GpuTexture == null)
                throw new InvalidOperationException("Could not allocate the frost mask.");
            var dispatch = ComputeDispatch.Rent(frostKernel, 1, 1);
            dispatch.SetSampledTexture(0, texture.GpuTexture, ComputeDispatchQueue.PointClampSampler);
            dispatch.SetStorageImage(1, image.GpuTexture);
            ComputeDispatchQueue.Enqueue(dispatch, image);
            return new Material(ShaderDatabase.Transparent) { mainTexture = image };
        }
        catch (Exception ex)
        {
            if (image != null)
            {
                ComputeDispatchQueue.CancelPending(image);
                image.Release();
            }
            frostKernel = null;
            Log.Warning($"[RimFactory Evolved] Falling back to CPU frost masks. {ex}");
            return null;
        }
    }

    private static Material MakeFrost(SpriteKey key)
    {
        var (texture, offset, scale) = key;
        int w = texture.width, h = texture.height, mip = 0;
        if (w <= 0 || h <= 0 || scale.x == 0 || scale.y == 0 ||
            !float.IsFinite(offset.x + offset.y + scale.x + scale.y)) return null;
        if (frostKernel != null && IcePattern.CanCompute(w, h, offset.x, offset.y, scale.x, scale.y) &&
            ComputeFrost(texture) is { } layerOnGpu) return layerOnGpu;
        while (Math.Max(w, h) > 256 && mip + 1 < texture.mipmapCount)
        {
            w = Math.Max(1, w / 2);
            h = Math.Max(1, h / 2);
            ++mip;
        }
        if ((long)w * h > 4096 * 4096) return null;
        int width = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.x) * w), 1, 256);
        int height = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(scale.y) * h), 1, 256);
        var source = TexturePixels.Read(texture, mip, out bool topDown);
        if (source.Length / 4 < w * h) return null;
        var alpha = new byte[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int sx = Mathf.FloorToInt((offset.x + scale.x * (x + .5f) / width) * w);
            int sy = Mathf.FloorToInt((offset.y + scale.y * (y + .5f) / height) * h);
            if ((uint)sx >= w || (uint)sy >= h) return null;
            if (topDown) sy = h - 1 - sy;
            alpha[y * width + x] = source[4 * (sy * w + sx) + 3];
        }
        var layer = new Color32[alpha.Length];
        return IcePattern.Frost(alpha, width, height, MemoryMarshal.AsBytes(layer.AsSpan()))
            ? CreateLayer(layer, width, height) : null;
    }

    internal static Material FrostLayer(PortSprite sprite) =>
        sprite.Material.mainTexture is Texture2D texture
            ? FrostLayer(new SpriteKey(texture, sprite.Material.mainTextureOffset, sprite.Material.mainTextureScale))
            : null;

    internal static void DrawRestingMist(Vector3 center, PortCooling settings, PortTransfer transfer)
    {
        if (!settings.ShowBillows(transfer)) return;
        // Only the 480-tick remainder is needed for exact frame selection on old maps.
        float clock = (uint)Find.TickManager.TicksGame % (3 * PortCooling.Frames);
        float age = transfer.Moving ? -transfer.Age - 1 : transfer.Intake ? 76 : transfer.Age;
        center.y = AltitudeLayer.ItemImportant.AltitudeFor(9);
        MistData.SetVector(Phase, new Vector4(clock, age, settings.RestingMist, 1));
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(center, Quaternion.identity, new Vector3(1.18f, 1, 1.18f)),
            Billows, 0, null, 0, MistData);
    }

    private static Material MakeMist()
    {
        const int w = 128, h = 64;
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + .5f) / w, v = (y + .5f) / h;
            float noise = IcePattern.Noise(u * 6, v * 5) * .66f + IcePattern.Noise(u * 13, v * 8) * .24f +
                .1f * IcePattern.Noise(u * 23, v * 18);
            float sx = (u - .5f) * 2.15f;
            float sy = (v - .5f) * 2.18f + .40f * (noise - .5f) + .25f * MathF.Sin(9 * u);
            float radius = sx * sx + sy * sy;
            float density = IcePattern.Smooth((1.05f - radius + .54f * (noise - .5f)) * 1.14f) *
                IcePattern.Smooth((1 - radius) * 3.7f);
            var color = Color.Lerp(new Color(.42f, .81f, 1f), new Color(.90f, .99f, 1f), noise);
            color.a = density * (.46f + .54f * noise);
            pixels[y * w + x] = color;
        }
        return CreateLayer(pixels, w, h, DefDatabase<ShaderTypeDef>.GetNamed("RFE_PortMist").Shader);
    }

    private static Mesh BuildWisps()
    {
        // The vertex height identifies the wisp. Keep the original transparent draw order.
        var vertices = new Vector3[16];
        var triangles = new int[24];
        for (int i = 0; i < 4; ++i)
        {
            int v = i * 4, t = i * 6;
            vertices[v] = new(-.5f, i, -.5f);
            vertices[v + 1] = new(.5f, i, -.5f);
            vertices[v + 2] = new(-.5f, i, .5f);
            vertices[v + 3] = new(.5f, i, .5f);
            triangles[t] = triangles[t + 3] = v;
            triangles[t + 1] = v + 2;
            triangles[t + 2] = triangles[t + 4] = v + 3;
            triangles[t + 5] = v + 1;
        }
        var mesh = new Mesh { name = "RFE cooling mist" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(3, 1, 3));
        return mesh;
    }

    internal static void DrawMist(PortCooling settings, Vector3 center, int age, bool intake)
    {
        if (!settings.Mist || age < 5 || age >= 64) return;
        float seed = IcePattern.Hash((int)center.x, (int)center.z);
        int elapsed = age - (intake ? 10 : 5);
        if (elapsed <= 0 || elapsed >= 54 || settings.MistAmount == 0) return;
        center.y = AltitudeLayer.ItemImportant.AltitudeFor(8);
        MistData.SetVector(Phase, new Vector4(elapsed, settings.MistAmount * .01f, seed, 0));
        Graphics.DrawMesh(Wisps, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
            vapor ??= MakeMist(), 0, null, 0, MistData);
    }
}
