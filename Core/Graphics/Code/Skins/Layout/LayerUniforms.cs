using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectRimFactory.Skins.Layout;

// Everything about one layer that stays the same while the machine works, as RFE_PackLayer.glsl expects it.
internal static class LayerUniforms
{
    // The size is that of the machine picture in cells. A mirrored machine moves the areas, but the pictures and texts stay readable.
    internal static IEnumerable<(string Name, Vector4 Value)> For(Layer layer, TextTemplate text, float width, float height,
        bool mirrored, bool direct, float aspect, float capacity)
    {
        yield return ("_Frame", new Vector4(width, height, text != null ? 1 : 0, direct ? 1 : 0));
        var area = layer.Numbers("area");
        if (mirrored)
            area = [new Linear(100 - area[0].Base - area[2].Base, -area[0].Factor - area[2].Factor, area[0].Value ?? area[2].Value), area[1], area[2], area[3]];
        foreach (var pair in Pair("_Area", area)) yield return pair;
        var color = layer.Color;
        yield return ("_Tint", new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, 1));
        Linear rotate = layer.Numbers("rotate")[0], opacity = layer.Numbers("opacity")[0];
        if (text == null)
        {
            foreach (var pair in Pair("_Visible", layer.Numbers("visible"))) yield return pair;
            foreach (var pair in Pair("_Look", [rotate, opacity, layer.Numbers("reveal")[0], default])) yield return pair;
            yield return ("_Fit", new Vector4(aspect, layer["fit"] != "stretch" && layer["source"] != "" ? 1 : 0, 0, 0));
            yield break;
        }
        foreach (var pair in Pair("_Look", [rotate, opacity, default, default])) yield return pair;
        var numbers = new (int Digits, bool Decimal)[text.Names.Length];
        for (int i = 0; i < numbers.Length; i++)
        {
            var (value, digits) = Number(text.Names[i], capacity);
            numbers[i] = (digits, value.W > 0);
            yield return ("_Number" + i, value);
        }
        yield return ("_Words", new Vector4(text.Words[0], text.Words[1], text.Words[2], text.Digit));
        yield return ("_Strip", new Vector4(text.Width, text.Height, text.Point, TextTemplate.Gap));
        // The size of the letters follows the longest number, so that it does not change while the number runs.
        yield return ("_Fit", new Vector4(text.Widest(numbers), 0, layer["align"] switch { "left" => 0, "right" => 1, _ => .5f }, 0));
    }

    // Base, factor for the share of the job or charge, factor for the remaining seconds, decimals. Then the most digits before the point.
    private static (Vector4, int) Number(string name, float capacity) => name switch
    {
        "progress" or "charge" => (new Vector4(0, 100, 0, 0), 3),
        "timeleft" => (new Vector4(.999f, 0, 1, 0), 4),
        "stored" => (new Vector4(.5f, capacity, 0, 0), DigitsOf(capacity)),
        "capacity" => (new Vector4(capacity, 0, 0, 0), DigitsOf(capacity)),
        _ => throw new ArgumentException(name)
    };

    private static int DigitsOf(float number) => ((int)number).ToString(System.Globalization.CultureInfo.InvariantCulture).Length;

    // Which of the running values of the shader a number follows.
    private static float Source(Linear n) => n.Value switch { "turn" => 1, "swing" => 2, _ => 0 };

    // A percent value runs from 0 to 100, the shader counts from 0 to 1.
    private static IEnumerable<(string, Vector4)> Pair(string name, Linear[] n)
    {
        yield return (name, new Vector4(n[0].Base, n[1].Base, n[2].Base, n[3].Base));
        yield return (name + "Live", new Vector4(n[0].Factor, n[1].Factor, n[2].Factor, n[3].Factor) * 100);
        yield return (name + "Of", new Vector4(Source(n[0]), Source(n[1]), Source(n[2]), Source(n[3])));
    }
}
