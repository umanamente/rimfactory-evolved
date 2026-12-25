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
/// A small picture of the colony for the wagon window. One cell of the map is one pixel. It is painted row by row
/// while the player looks at it. The time for one frame is limited, so a large map only takes more frames.
/// </summary>
internal sealed class WagonMap : IDisposable
{
    // Milliseconds in one frame: for the first picture, and later for its changes.
    private const double First = 3, Later = .15;
    private static readonly Color32 Fog = new(32, 40, 44, 255);
    private static readonly Dictionary<Def, Color> tones = [];
    private static readonly Stopwatch clock = new();

    private Texture2D picture;
    private Color32[] pixels;
    private Map map;
    private int row;
    private bool complete;

    internal Texture Picture => picture;
    internal bool Complete => complete;

    internal void Update(Map current)
    {
        if (map != current)
        {
            Dispose();
            map = current;
            pixels = new Color32[map.Size.x * map.Size.z];
            Array.Fill(pixels, Fog);
            picture = new Texture2D(map.Size.x, map.Size.z, TextureFormat.RGBA32, false) { name = "RFE wagon map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        }
        double limit = complete ? Later : First;
        clock.Restart();
        do Paint(row++);
        while (row < map.Size.z && clock.Elapsed.TotalMilliseconds < limit);
        // The first picture appears from the bottom up. Later changes are shown once for the whole map.
        if (complete && row < map.Size.z) return;
        picture.SetPixels32(pixels);
        picture.Apply(false);
        if (row < map.Size.z) return;
        (row, complete) = (0, true);
    }

    private void Paint(int z)
    {
        int width = map.Size.x, height = map.Size.z, start = z * width;
        var edifices = map.edificeGrid.InnerArray;
        bool Tall(int x, int row) => x >= 0 && x < width && row >= 0 && row < height && edifices[row * width + x] is { } b && b.def.Fillage == FillCategory.Full;
        for (int x = 0; x < width; x++)
        {
            int i = start + x;
            if (map.fogGrid.IsFogged(i)) { pixels[i] = Fog; continue; }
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
            pixels[i] = color;
        }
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
        (picture, pixels, map, row, complete) = (null, null, null, 0, false);
    }
}
