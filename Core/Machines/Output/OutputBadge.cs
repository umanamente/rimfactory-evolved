using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.Output;

// Screen coordinates relative to the top left of the occupied rectangle.
// Only the command handles input. The perimeter is part of its icon.
internal readonly record struct OutputBadge(int Width, int Height, bool Corners, int X, int Y)
{
    private const int Mixed = -2;

    internal static OutputBadge For(CompOutputAdjustable machine)
    {
        var bounds = machine.parent.OccupiedRect();
        var cell = machine.CurrentCell;
        return new(bounds.Width, bounds.Height, machine.OutputCells.Count > 2 * (bounds.Width + bounds.Height),
            cell.x - bounds.minX, bounds.maxZ - cell.z);
    }

    internal OutputBadge Merge(OutputBadge other)
    {
        if (this == other) return this;
        if (Width != other.Width || Height != other.Height || Corners != other.Corners)
            return new(3, 3, true, Mixed, Mixed);
        return this with { X = Mixed, Y = Mixed };
    }

    // Reuse the same frame for every output of a given footprint. The two
    // foreground markers are shared by every button, regardless of size.
    private static readonly Dictionary<(int, int, bool), Texture2D> Frames = new();
    private static Texture2D selected;
    private static Texture2D input;
    private static Texture2D split;
    private static Texture2D multiple;
    private const int Size = 128;

    private static float Position(int index, int length) =>
        index < 0 ? 11.5f : index >= length ? 116.5f : 21f + (index + .5f) * 86f / length;

    private float Square => Math.Min(17.4f, 80f / Math.Max(Width, Height));

    internal void Draw(Rect rect, bool lowLight)
    {
        float scale = rect.width * .85f / Size;
        var origin = rect.center - Vector2.one * (Size * scale * .5f);
        var old = GUI.color;
        if (lowLight) GUI.color = new Color(1f, 1f, 1f, .6f);
        DrawFrame(origin, scale);
        if (X == Mixed)
        {
            multiple ??= MakeEllipsis();
            GUI.DrawTexture(new Rect(origin.x + 32 * scale, origin.y + 105 * scale, 64 * scale, 23 * scale), multiple);
        }
        else
        {
            DrawMarker(origin, scale, X, Y, Square + 2, selected ??= MakeHighlight());
        }
        GUI.color = old;
    }

    internal static void DrawRoute(Rect rect, bool lowLight, RouteBadge route)
    {
        var badge = new OutputBadge(1, 1, false, 0, 0);
        float scale = rect.width * .85f / Size;
        var origin = rect.center - Vector2.one * (Size * scale * .5f);
        var old = GUI.color;
        if (lowLight) GUI.color = new Color(1f, 1f, 1f, .6f);
        badge.DrawFrame(origin, scale);
        for (int direction = 0; direction < 4; direction++)
        {
            int flag = 1 << direction;
            bool takes = (route.Inputs & flag) != 0;
            bool delivers = (route.Outputs & flag) != 0;
            if (!takes && !delivers) continue;
            int x = direction == 1 ? 1 : direction == 3 ? -1 : 0;
            int y = direction == 2 ? 1 : direction == 0 ? -1 : 0;
            bool shared = ((route.SharedInputs | route.SharedOutputs) & flag) != 0;
            float side = shared || takes && delivers ? badge.Square + 2 : badge.Square * .55f;
            Texture2D marker;
            if (takes && delivers) marker = split ??= MakeSplit();
            else if (takes) marker = input ??= MakeHighlight(0xb4e8ff, 0x52b7ec, 0xe9f8ff);
            else marker = selected ??= MakeHighlight();
            badge.DrawMarker(origin, scale, x, y, side, marker);
        }
        GUI.color = old;
    }

    private void DrawFrame(Vector2 origin, float scale)
    {
        var key = (Width, Height, Corners);
        if (!Frames.TryGetValue(key, out var frame)) Frames[key] = frame = MakeFrame();
        GUI.DrawTexture(new Rect(origin, Vector2.one * (Size * scale)), frame);
    }

    private void DrawMarker(Vector2 origin, float scale, int x, int y, float side, Texture2D marker)
    {
        GUI.DrawTexture(new Rect(origin.x + (Position(x, Width) - side / 2) * scale,
            origin.y + (Position(y, Height) - side / 2) * scale, side * scale, side * scale), marker);
    }

    private Texture2D MakeFrame()
    {
        var pixels = new Color32[Size * Size];
        void Mark(float x, float y, float side)
        {
            Box(pixels, Size, x, y, side, side, 3, 0x091218);
            Box(pixels, Size, x, y, side * .7f, side * .7f, 2, 0x86a3af, 0x486572);
        }
        for (int x = Corners ? -1 : 0; x < Width + (Corners ? 1 : 0); x++)
        {
            Mark(Position(x, Width), Position(-1, Height), Square);
            Mark(Position(x, Width), Position(Height, Height), Square);
        }
        for (int y = 0; y < Height; y++)
        {
            Mark(Position(-1, Width), Position(y, Height), Square);
            Mark(Position(Width, Width), Position(y, Height), Square);
        }
        return Texture(pixels, Size);
    }

    private static Texture2D MakeHighlight(int top = 0xffed9c, int bottom = 0xffb020, int core = 0xfffbd9)
    {
        var pixels = new Color32[20 * 20];
        Box(pixels, 20, 10, 10, 20, 20, 3, 0x091218);
        Box(pixels, 20, 10, 10, 15, 15, 2, top, bottom);
        Box(pixels, 20, 10, 10, 7, 7, 1, core);
        return Texture(pixels, 20);
    }

    private static Texture2D MakeSplit()
    {
        var pixels = new Color32[20 * 20];
        Box(pixels, 20, 10, 10, 20, 20, 3, 0x091218);
        Box(pixels, 20, 10, 10, 15, 15, 2, 0x68c8ff);
        var blue = new Color32(0x68, 0xc8, 0xff, 255);
        var gold = new Color32(0xff, 0xbf, 0x3f, 255);
        for (int y = 0; y < 20; y++)
            for (int x = 10; x < 20; x++)
                if (pixels[y * 20 + x].Equals(blue)) pixels[y * 20 + x] = gold;
        return Texture(pixels, 20);
    }

    private static Texture2D MakeEllipsis()
    {
        var pixels = new Color32[64 * 23];
        Box(pixels, 64, 32, 11.5f, 64, 23, 10, 0x091218);
        for (int x = 17; x <= 47; x += 15) Box(pixels, 64, x, 11.5f, 9, 9, 4.5f, 0xffdc62);
        return Texture(pixels, 64);
    }

    private static Texture2D Texture(Color32[] pixels, int width)
    {
        var texture = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, true);
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private static void Box(Color32[] pixels, int stride, float cx, float cy, float w, float h,
        float radius, int top, int bottom = -1)
    {
        static Color32 Rgb(int c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        radius = Math.Min(radius, Math.Min(w, h) / 2);
        int rows = pixels.Length / stride;
        for (int y = (int)Math.Ceiling(cy - h / 2 - .5f); y + .5f < cy + h / 2; y++)
        {
            float dy = Math.Max(0, Math.Abs(y + .5f - cy) - h / 2 + radius);
            var color = bottom < 0 ? Rgb(top) : Color32.Lerp(Rgb(top), Rgb(bottom), (y + .5f - cy) / h + .5f);
            for (int x = (int)Math.Ceiling(cx - w / 2 - .5f); x + .5f < cx + w / 2; x++)
            {
                float dx = Math.Max(0, Math.Abs(x + .5f - cx) - w / 2 + radius);
                if (dx * dx + dy * dy <= radius * radius) pixels[(rows - y - 1) * stride + x] = color;
            }
        }
    }
}

// The two shared masks distinguish unanimous directions from partial group assignments.
internal readonly record struct RouteBadge(int Inputs, int Outputs, int SharedInputs, int SharedOutputs)
{
    internal RouteBadge(int inputs, int outputs) : this(inputs, outputs, inputs, outputs) { }

    internal RouteBadge Merge(RouteBadge other) => new(Inputs | other.Inputs, Outputs | other.Outputs,
        SharedInputs & other.SharedInputs, SharedOutputs & other.SharedOutputs);

    internal void Draw(Rect rect, bool lowLight) => OutputBadge.DrawRoute(rect, lowLight, this);
}
