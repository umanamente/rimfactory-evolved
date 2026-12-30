using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using ProjectRimFactory.Skins.Layout;
using UnityEngine;
using Verse;
using Waylith.Graphics.Textures;
using GpuTextureService = Waylith.Rendering.GpuTextureService;
using LoadedTextureData = Waylith.Rendering.LoadedTextureData;
using LoadedTextureFormat = Waylith.Rendering.LoadedTextureFormat;

namespace ProjectRimFactory.Skins;

// Replaces the pixels inside the loaded texture. Every material, icon and static field
// that already holds the texture shows the new picture without a change of its own code.
internal static class SkinTextures
{
    // The static atlas keeps a copy of small building textures, which is made at startup.
    private static readonly HashSet<Texture2D> OutsideAtlas = new();
    private static bool patched;

    internal static bool Replaced(Texture2D texture) => OutsideAtlas.Contains(texture);

    // Returns the reason if the picture cannot be used.
    internal static string Problem(Texture2D texture, string file) => SourceOf(texture) is { } original
        ? PngSize.Problem(file, PngSize.Of(original)) : "the original file cannot be found, so it could not be restored";

    internal static void Replace(Texture2D texture, string file)
    {
        Patch();
        // First, so that a failed load can be undone.
        OutsideAtlas.Add(texture);
        Load(texture, file);
    }

    internal static void Restore(Texture2D texture)
    {
        if (OutsideAtlas.Remove(texture)) Load(texture, SourceOf(texture));
    }

    // A picture for the window only. The caller destroys it.
    internal static Texture2D Preview(string file)
    {
        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, true);
        Load(texture, file);
        return texture;
    }

    internal static string SourceOf(Texture2D texture)
    {
        string path = (texture.CoreTexture as Waylith.Rendering.Texture2D)?.SourcePath;
        return path != null && File.Exists(path) && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    // The game's own file decoder: it also spreads the colour of the edge under the transparent pixels.
    private static readonly Func<string, LoadedTextureData> Decode = AccessTools.MethodDelegate<Func<string, LoadedTextureData>>(
        AccessTools.Method(typeof(GpuTextureService), "DecodeTextureFile"));

    // A picture that the mod draws itself, from white pixels with the given opacity. The caller destroys it.
    internal static Texture2D FromAlpha(byte[] alpha, int width, int height)
    {
        var pixels = new byte[alpha.Length * 4];
        Array.Fill(pixels, (byte)255);
        for (int i = 0; i < alpha.Length; i++) pixels[i * 4 + 3] = alpha[i];
        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        Fill(texture, pixels, width, height);
        return texture;
    }

    private static readonly Dictionary<Texture, Texture> Trims = new();

    // The picture of an item without its empty edge. A few items are ever shown, so the copies are kept.
    internal static Texture Trimmed(Texture item)
    {
        if (Trims.TryGetValue(item, out var known) && known != null) return known;
        int width = item.width, height = item.height;
        var target = RenderTexture.GetTemporary(width, height);
        var before = RenderTexture.active;
        Graphics.Blit(item, target);
        RenderTexture.active = target;
        var all = new Texture2D(width, height, TextureFormat.RGBA32, false);
        all.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(target);
        var pixels = all.GetPixels32();
        UnityEngine.Object.Destroy(all);
        if (OpaqueArea.Of(Array.ConvertAll(pixels, p => p.a), width, height) is not var (left, low, wide, high)) return Trims[item] = item;
        var part = new Color32[wide * high];
        for (int y = 0; y < high; y++) Array.Copy(pixels, (low + y) * width + left, part, y * wide, wide);
        var trimmed = new Texture2D(wide, high, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        trimmed.SetPixels32(part);
        trimmed.Apply(true);
        return Trims[item] = trimmed;
    }

    private static void Load(Texture2D texture, string file)
    {
        var picture = Decode(file);
        if (picture.Format != LoadedTextureFormat.Rgba32) throw new InvalidDataException("The picture must have 8 bits per channel.");
        ((Waylith.Rendering.Texture2D)texture.CoreTexture).Opaque = picture.Opaque;
        Fill(texture, picture.Levels[0], picture.Width, picture.Height);
        // Texture2D.Compress would also store these pixels in the disk cache of the original file.
        if (Prefs.TextureCompression)
            ((Waylith.Rendering.Texture2D)texture.CoreTexture).CompressInPlace(TextureCompressionSettings.Target, TextureCompressionSettings.Quality);
    }

    private static void Fill(Texture2D texture, byte[] pixels, int width, int height)
    {
        var core = (Waylith.Rendering.Texture2D)texture.CoreTexture;
        int mips = TexturePixelData.CalculateMipCount(width, height);
        // The same smaller copies for a distant camera as the game makes when it loads a file.
        var levels = TexturePixelData.GenerateRgba32MipChain(pixels, width, height, mips, parallel: true);
        core.ReplaceCpuData(width, height, LoadedTextureFormat.Rgba32, levels, mips, linear: false, upload: false);
        core.CpuData.Swizzle = default;
        core.Apply(updateMipmaps: false);
    }

    // Without packs the game runs its own method unchanged.
    private static void Patch()
    {
        if (patched) return;
        patched = true;
        new Harmony("umanamente.rfe.skins").Patch(
            AccessTools.Method(typeof(Graphic), nameof(Graphic.TryGetTextureAtlasReplacementInfo)),
            prefix: new HarmonyMethod(typeof(SkinTextures), nameof(KeepOwnTexture)));
    }

    private static bool KeepOwnTexture(Material mat, ref Material material, ref Vector2[] uvs, ref Color32 vertexColor,
        ref bool __result)
    {
        if (OutsideAtlas.Count == 0 || mat.mainTexture is not Texture2D texture || !OutsideAtlas.Contains(texture)) return true;
        material = mat;
        uvs = null;
        vertexColor = new Color32(255, 255, 255, 255);
        __result = false;
        return false;
    }
}
