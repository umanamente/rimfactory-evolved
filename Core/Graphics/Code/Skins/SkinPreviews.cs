using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// Pictures of looks that are not in use. They are loaded when they are first drawn, one per frame,
// and take video memory only while the window is open.
internal sealed class SkinPreviews
{
    private readonly Dictionary<string, Texture2D> loaded = new();
    private int lastFrame;

    // The picture of the machine in the pack, or the original if the pack is null or keeps it.
    internal Texture Get(MachineLookDef machine, SkinPack pack)
    {
        if (machine.Picture == "") return BaseContent.ClearTex;
        var used = ContentFinder<Texture2D>.Get(machine.Picture);
        string file = pack?.Texture(machine, machine.Picture) ?? SkinTextures.SourceOf(used);
        if (file == null) return used;
        if (loaded.TryGetValue(file, out var picture)) return picture ?? used;
        if (Time.frameCount == lastFrame) return BaseContent.ClearTex;
        lastFrame = Time.frameCount;
        try { picture = SkinTextures.Preview(file); }
        catch (Exception e) { Log.Warning($"[RimFactory] {file} cannot be shown. {e.Message}"); }
        loaded[file] = picture;
        return picture ?? used;
    }

    internal void Clear()
    {
        foreach (var picture in loaded.Values)
            if (picture != null) UnityEngine.Object.Destroy(picture);
        loaded.Clear();
    }
}
