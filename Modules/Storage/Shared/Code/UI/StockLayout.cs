using System;

namespace ProjectRimFactory.Storage.UI;

// More specific branches win even when a mod lists multiple categories in a different order.
internal enum StockSection { All, Materials, Food, Products, Medical, Gear, Other }
internal enum StockOrder { Most, Least, Name, Stacks }

internal static class StockSections
{
    internal static StockSection Branch(string name) => name switch
    {
        "Medicine" or "BodyParts" => StockSection.Medical,
        "Apparel" or "Weapons" => StockSection.Gear,
        "Foods" => StockSection.Food,
        "ResourcesRaw" or "Textiles" or "Chunks" => StockSection.Materials,
        "Manufactured" or "Buildings" => StockSection.Products,
        _ => StockSection.Other
    };

    internal static int Priority(StockSection section) => section switch
    {
        StockSection.Medical => 0,
        StockSection.Gear => 1,
        StockSection.Food => 2,
        StockSection.Materials => 3,
        StockSection.Products => 4,
        _ => 5
    };
}

// A single source of geometry for scrolling, hit testing, paging and visible rows.
internal readonly struct StockLayout(int count, int columns, int pitch, int viewport, int gap)
{
    // Match ITab_ContentsBase in game UI units, independently of monitor scaling.
    internal const int DefaultWidth = 460;
    internal static int Width(int requested, int screen) => Math.Min(Math.Max(DefaultWidth, requested), screen - 8);
    internal static int ColumnsFor(int width, bool compact) => Math.Max(1, (width - 18 + (compact ? 4 : 5)) / (compact ? 68 : 106));
    internal int Pitch => pitch;
    internal int Height => Math.Max(0, (count + columns - 1) / columns * pitch - gap);
    internal int End => Math.Max(0, Height - viewport);
    internal int Page => Math.Max(1, (viewport + gap) / pitch) * pitch;
    internal float Clamp(float y) => Math.Clamp(y, 0, End);
    internal int First(float y) => Math.Min(count, ((int)Clamp(y) + gap) / pitch * columns);
    internal int After(float y) => Math.Min(count, (int)Math.Ceiling((Clamp(y) + viewport) / pitch) * columns);
    internal float Reveal(int index, float y)
    {
        if (index < 0 || index >= count) return Clamp(y);
        var top = index / columns * pitch;
        return Clamp(Math.Min(top, Math.Max(y, top + pitch - gap - viewport)));
    }
}
