using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ProjectRimFactory.Skins.Layout;

// A font as the designer's program prepares it: each character is a picture of the distance to its outline,
// so that the text stays sharp in any size. The game does not need to read TTF files.
// The file is compressed with GZip: "RFE font 1", the height, the count, a line for each character
// ("code width left advance"), then the pixels of all characters in the same order.
internal sealed class PackFont
{
    internal const string Extension = ".rfefont";
    private const string Header = "RFE font 1";

    private readonly record struct Glyph(int Start, int Width, float Left, float Advance);

    internal readonly int Height;
    private readonly Dictionary<char, Glyph> glyphs = new();
    private readonly byte[] pixels;

    internal PackFont(Stream file)
    {
        using var data = new MemoryStream();
        using (var packed = new GZipStream(file, CompressionMode.Decompress)) packed.CopyTo(data);
        data.Position = 0;
        if (Line(data) != Header) throw new InvalidDataException("It is not a font for this version.");
        Height = int.Parse(Line(data), CultureInfo.InvariantCulture);
        int count = int.Parse(Line(data), CultureInfo.InvariantCulture), start = 0;
        for (int i = 0; i < count; i++)
        {
            string[] p = Line(data).Split(' ');
            int width = int.Parse(p[1], CultureInfo.InvariantCulture);
            glyphs[(char)int.Parse(p[0], CultureInfo.InvariantCulture)] = new Glyph(start, width,
                float.Parse(p[2], CultureInfo.InvariantCulture), float.Parse(p[3], CultureInfo.InvariantCulture));
            start += width * Height;
        }
        pixels = new byte[start];
        data.ReadExactly(pixels);
    }

    private static string Line(Stream data)
    {
        var text = new StringBuilder();
        for (int c; (c = data.ReadByte()) != '\n';) text.Append(c >= 0 ? (char)c : throw new EndOfStreamException());
        return text.ToString();
    }

    internal bool Has(char c) => glyphs.ContainsKey(c);

    internal float Advance(char c) => glyphs.TryGetValue(c, out var glyph) ? glyph.Advance : 0;

    // Adds the character to a picture of the same height. Returns the width to the next one.
    internal float Draw(char c, byte[] target, int stride, float pen)
    {
        if (!glyphs.TryGetValue(c, out var glyph)) return 0;
        int left = (int)MathF.Round(pen + glyph.Left);
        for (int x = Math.Max(0, -left); x < glyph.Width && left + x < stride; x++)
            for (int y = 0; y < Height; y++)
            {
                ref byte pixel = ref target[y * stride + left + x];
                pixel = Math.Max(pixel, pixels[glyph.Start + y * glyph.Width + x]);
            }
        return glyph.Advance;
    }
}
