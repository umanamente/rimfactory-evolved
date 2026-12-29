using System;
using System.Buffers.Binary;
using System.IO;

namespace ProjectRimFactory.Skins.Layout;

// The size of a PNG picture, read from its first bytes.
internal static class PngSize
{
    // Zeros if the file is not a PNG picture.
    internal static (int Width, int Height) Of(string file)
    {
        Span<byte> header = stackalloc byte[24];
        using var stream = File.OpenRead(file);
        return stream.ReadAtLeast(header, 24, false) < 24 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G' ? default
            : (BinaryPrimitives.ReadInt32BigEndian(header[16..]), BinaryPrimitives.ReadInt32BigEndian(header[20..]));
    }

    // Returns the reason if the picture cannot take the place of an original of this size.
    internal static string Problem(string file, (int Width, int Height) original)
    {
        var (width, height) = Of(file);
        if (width == 0) return "it is not a PNG file";
        if (original.Width == 0) return "the original file cannot be read";
        long a = (long)width * original.Height, b = (long)height * original.Width;
        return Math.Abs(a - b) > Math.Max(a, b) / 100
            ? $"its size {width}x{height} has other proportions than the original {original.Width}x{original.Height}" : null;
    }
}
