using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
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
    internal static string Problem(Texture2D texture, string file)
    {
        if (SourceOf(texture) == null) return "the original file cannot be found, so it could not be restored";
        Span<byte> header = stackalloc byte[24];
        using var stream = File.OpenRead(file);
        if (stream.ReadAtLeast(header, 24, false) < 24 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G')
            return "it is not a PNG file";
        int width = BinaryPrimitives.ReadInt32BigEndian(header[16..]), height = BinaryPrimitives.ReadInt32BigEndian(header[20..]);
        using var original = File.OpenRead(SourceOf(texture));
        if (original.ReadAtLeast(header, 24, false) < 24) return "the original file cannot be read";
        long w = BinaryPrimitives.ReadInt32BigEndian(header[16..]), h = BinaryPrimitives.ReadInt32BigEndian(header[20..]);
        return Math.Abs(width * h - height * w) > Math.Max(width * h, height * w) / 100
            ? $"its size {width}x{height} has other proportions than the original {w}x{h}" : null;
    }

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
