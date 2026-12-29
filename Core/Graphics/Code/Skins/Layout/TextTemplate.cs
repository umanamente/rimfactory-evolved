using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjectRimFactory.Skins.Layout;

// A text with values splits into fixed words and numbers. The words and the ten digits are drawn once into a strip.
// The shader puts them together, so a running number needs no work of the processor.
internal sealed class TextTemplate
{
    internal const int MaxValues = 2;
    private const string Digits = "0123456789.";
    // Empty columns between the parts of the strip, so that smooth sampling does not touch the next part.
    internal const int Gap = 6;
    private static readonly Regex Value = new(@"\{(\w+)\}", RegexOptions.CultureInvariant);

    internal readonly string[] Names;
    internal readonly byte[] Pixels;
    internal readonly int Width, Height;
    // Widths in strip pixels: the words before, between and after the numbers, one digit, the decimal point.
    internal readonly float[] Words = new float[MaxValues + 1];
    internal readonly float Digit, Point;
    // Characters that the font does not have.
    internal readonly string Missing;

    internal static string[] ValuesOf(string text) => Value.Matches(text).Select(m => m.Groups[1].Value).ToArray();

    internal TextTemplate(string text, PackFont font)
    {
        Names = ValuesOf(text);
        var words = Value.Split(text).Where((_, i) => i % 2 == 0).ToArray();
        Missing = new string(string.Concat(words).Where(c => !font.Has(c)).Distinct().ToArray());
        Height = font.Height;
        Digit = MathF.Ceiling(Digits.Max(c => font.Advance(c)));
        Point = MathF.Ceiling(font.Advance('.'));
        for (int i = 0; i < words.Length; i++) Words[i] = MathF.Ceiling(words[i].Sum(font.Advance));

        var parts = new List<(string Text, float Width)>();
        for (int i = 0; i < Words.Length; i++) parts.Add((i < words.Length ? words[i] : "", Words[i]));
        foreach (char digit in Digits) parts.Add((digit.ToString(), digit == '.' ? Point : Digit));
        Width = (int)parts.Sum(p => p.Width + Gap) + Gap;
        Pixels = new byte[Width * Height];
        float left = Gap;
        foreach (var (part, width) in parts)
        {
            // Digits stand in the middle of equal columns. Otherwise a running number would tremble.
            float pen = left + (width - part.Sum(font.Advance)) / 2;
            foreach (char c in part) pen += font.Draw(c, Pixels, Width, pen);
            left += width + Gap;
        }
    }

    // The widest that the text can get, for numbers with the given counts of digits.
    internal float Widest(params (int Digits, bool Decimal)[] numbers) =>
        Words.Sum() + numbers.Sum(n => n.Digits * Digit + (n.Decimal ? Point + Digit : 0));
}
