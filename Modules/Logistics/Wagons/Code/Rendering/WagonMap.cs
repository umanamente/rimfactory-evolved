using System;
using System.Collections.Generic;
using System.Diagnostics;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Object = UnityEngine.Object;

namespace ProjectRimFactory.Wagons;

/// <summary>
/// A small picture of the colony for the wagon window. One cell of the map is one pixel. It is painted in
/// small parts in the background, so it is ready before the player opens the window. The average colours of all
/// pictures take much longer than the painting itself, so a map with wagons reads them while the save loads.
/// </summary>
internal sealed class WagonMap : IDisposable
{
    // Milliseconds in one frame: while the player waits for the picture or looks at it, and in the background.
    private const double First = 3, Later = .15, Quiet = .05, Paused = 1;
    // Seconds between two pictures that nobody looks at. They may be a little old.
    private const float Rest = 60;
    private static readonly Color32 Fog = new(32, 40, 44, 255);
    private static readonly Dictionary<Def, Color> tones = [];
    private static readonly Stopwatch clock = new();
    // Whether the last cell needed the colour of a new picture. That can take as long as thousands of cells.
    private static bool measured;

    private Texture2D picture;
    private Map map;
    // Only while a picture is painted. In between, the texture alone needs memory.
    private Color32[] pixels;
    private int next;
    private bool complete, stale;
    private float ready, painted;

    /// <summary>The whole picture, or nothing until it is ready.</summary>
    internal Texture Picture => complete ? picture : null;
    /// <summary>From 0 to 1 while a new picture appears.</summary>
    internal float Opacity => Mathf.Clamp01((Time.realtimeSinceStartup - ready) / .25f);
    internal bool Complete => complete;

    /// <summary>Reads the colours of everything on the map, behind the loading screen.</summary>
    internal static void Prepare(Map current)
    {
        for (int i = 0; i < current.cellIndices.NumGridCells; i++) Shade(current, i);
    }

    /// <summary>Goes on with the picture while the window is closed.</summary>
    internal void Upkeep(Map current)
    {
        if (map == current && complete && next == 0 && !stale && Time.realtimeSinceStartup - painted < Rest) return;
        Update(current, Find.TickManager.Paused ? Paused : Quiet);
    }

    /// <summary>The player looks at the map again, so its changes should not take long to appear.</summary>
    internal void Refresh() => stale = true;

    internal void Update(Map current) => Update(current, complete && !stale ? Later : First);

    private void Update(Map current, double limit)
    {
        if (map != current)
        {
            Dispose();
            map = current;
        }
        pixels ??= new Color32[map.cellIndices.NumGridCells];
        clock.Restart();
        do
        {
            measured = false;
            pixels[next] = Shade(map, next);
            next++;
        }
        while (next < pixels.Length && (next % 64 != 0 && !measured || clock.Elapsed.TotalMilliseconds < limit));
        if (next < pixels.Length) return;
        Show();
        painted = Time.realtimeSinceStartup;
        if (!complete) ready = painted;
        (next, complete, stale) = (0, true, false);
    }

    // Every picture is a new texture, which the game does not have to keep in its own memory too.
    private void Show()
    {
        if (picture != null) Object.Destroy(picture);
        picture = new Texture2D(map.Size.x, map.Size.z, TextureFormat.RGBA32, false) { name = "RFE wagon map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        picture.SetPixels32(pixels);
        picture.Apply(false, true);
        pixels = null;
    }

    private static Color32 Shade(Map map, int i)
    {
        int width = map.Size.x, height = map.Size.z, x = i % width, z = i / width;
        var edifices = map.edificeGrid.InnerArray;
        bool Tall(int x, int row) => x >= 0 && x < width && row >= 0 && row < height && edifices[row * width + x] is { } b && b.def.Fillage == FillCategory.Full;
        if (map.fogGrid.IsFogged(i)) return Fog;
        Color color;
        float light = 1;
        if (edifices[i] is { } building)
        {
            // Rocks and walls have the colour of their material. Their pictures are only masks.
            bool rock = building.def.building.isNaturalRock;
            color = rock || building.def.MadeFromStuff ? building.DrawColor : Tone(building.def, building.Graphic, building.def.uiIconColor);
            if (rock) color *= .62f;
        }
        else
        {
            color = Ground(map.terrainGrid.TerrainAt(i), map.terrainGrid.ColorAt(i));
            var things = map.thingGrid.ThingsListAtFast(i);
            for (int k = 0; k < things.Count; k++)
            {
                if (things[k] is not Plant plant) continue;
                var leaf = Tone(plant.def, plant.def.graphic, new Color(.35f, .45f, .22f));
                color = Color.Lerp(color, leaf, plant.def.plant.IsTree ? .8f : plant.def.plant.Sowable ? .6f : .35f);
                break;
            }
        }
        // The light comes from the upper left, so that rocks and walls stand out.
        if (Tall(x, z)) light += (Tall(x, z + 1) ? 0 : .2f) + (Tall(x - 1, z) ? 0 : .2f) - (Tall(x, z - 1) ? 0 : .18f) - (Tall(x + 1, z) ? 0 : .18f);
        else if (Tall(x, z + 1) || Tall(x - 1, z)) light = .7f;
        color *= light;
        color.a = 1;
        return color;
    }

    private static Color Ground(TerrainDef terrain, ColorDef paint)
    {
        if (terrain.IsWater) return terrain.passability == Traversability.Impassable ? new Color(.17f, .29f, .37f) : new Color(.25f, .41f, .48f);
        var color = Tone(terrain, terrain.graphic, new Color(.5f, .5f, .48f));
        return paint == null ? color : Color.Lerp(color, paint.color, .7f);
    }

    /// <summary>The average colour of a picture. It is counted once for every kind of thing.</summary>
    private static Color Tone(BuildableDef def, Graphic graphic, Color other)
    {
        if (tones.TryGetValue(def, out var color)) return color;
        measured = true;
        color = other;
        try
        {
            var material = graphic?.MatSingle;
            if (material?.mainTexture is Texture2D texture && Average(texture) is { } average)
                color = average * material.color;
        }
        catch (Exception ex) when (ex is InvalidOperationException or NullReferenceException or ArgumentException)
        {
            // A strange picture of another mod only loses its colour here.
        }
        return tones[def] = color;
    }

    private static Color? Average(Texture2D texture)
    {
        int mip = 0;
        while (mip + 1 < texture.mipmapCount && Mathf.Max(texture.width, texture.height) >> (mip + 1) >= 16) mip++;
        var bytes = TexturePixels.Read(texture, mip, out _);
        if (bytes.IsEmpty && mip > 0) bytes = TexturePixels.Read(texture, 0, out _);
        long r = 0, g = 0, b = 0, a = 0;
        int step = Mathf.Max(1, bytes.Length / 4 / 1024) * 4;
        for (int i = 0; i + 3 < bytes.Length; i += step)
        {
            int alpha = bytes[i + 3];
            r += bytes[i] * alpha;
            g += bytes[i + 1] * alpha;
            b += bytes[i + 2] * alpha;
            a += alpha;
        }
        // Rough stone has only one channel. Its shader turns it into grey.
        if (g == 0 && b == 0) g = b = r;
        return a == 0 ? null : new Color(r / (a * 255f), g / (a * 255f), b / (a * 255f));
    }

    public void Dispose()
    {
        if (picture != null) Object.Destroy(picture);
        (picture, pixels, map, next, complete, stale) = (null, null, null, 0, false, false);
    }
}
