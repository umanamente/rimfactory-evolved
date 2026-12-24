using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace RimFactory.MachineTests;

// The desktop capture backend writes non-interlaced 8-bit RGB(A) PNGs.
// Check the pixels inside the declared physical region, not just the file hash.
internal sealed record FrameCheck(int Width, int Height, int Contrast, double Luma)
{
    private static readonly uint[] Table = CrcTable();
    private static uint[] CrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint v = i;
            for (int bit = 0; bit < 8; bit++) v = (v >> 1) ^ ((v & 1) == 0 ? 0u : 0xedb88320u);
            table[i] = v;
        }
        return table;
    }

    internal static FrameCheck Inspect(byte[] bytes, int width, int height, Shot shot, Action<int,byte[],int> sample = null)
    {
        if (bytes.Length < 33 || !bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}))
            throw new InvalidDataException("PNG signature.");
        using var data = new MemoryStream();
        int channels = 0;
        bool end = false;
        for (int pos = 8; pos <= bytes.Length - 12;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(pos));
            if (length < 0 || length > bytes.Length - pos - 12) throw new InvalidDataException("Invalid PNG chunk.");
            var kind = bytes.AsSpan(pos + 4,4);
            var payload = bytes.AsSpan(pos + 8,length);
            uint crc = uint.MaxValue;
            foreach (byte value in bytes.AsSpan(pos + 4,4 + length))
                crc = (crc >> 8) ^ Table[(crc ^ value) & 255];
            if (~crc != BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(pos + 8 + length)))
                throw new InvalidDataException("PNG checksum mismatch.");
            if (kind.SequenceEqual("IHDR"u8))
            {
                if (pos != 8 || length != 13 || BinaryPrimitives.ReadInt32BigEndian(payload) != width ||
                    BinaryPrimitives.ReadInt32BigEndian(payload[4..]) != height || payload[8] != 8 ||
                    payload[9] is not (2 or 6) || payload[12] != 0)
                    throw new InvalidDataException("Wrong capture format or dimensions.");
                channels = payload[9] == 6 ? 4 : 3;
            }
            if (kind.SequenceEqual("IDAT"u8)) data.Write(payload);
            pos += length + 12;
            if (kind.SequenceEqual("IEND"u8)) { end = pos == bytes.Length && length == 0; break; }
        }
        if (!end || channels == 0 || data.Length == 0 || shot.X < 0 || shot.Y < 0 || shot.Width < 8 ||
            shot.Height < 8 || shot.X > width - shot.Width || shot.Y > height - shot.Height)
            throw new InvalidDataException("Incomplete PNG or region outside viewport.");
        data.Position = 0;
        using var stream = new ZLibStream(data, CompressionMode.Decompress);
        var previous = new byte[checked(width * channels)];
        var row = new byte[previous.Length];
        int min = 255, max = 0;
        long sum = 0;
        for (int y = 0; y < height; y++)
        {
            var filter = stream.ReadByte();
            stream.ReadExactly(row);
            for (int p = 0; p < row.Length && filter != 0; p++)
            {
                int a = p < channels ? 0 : row[p - channels], b = previous[p], c = p < channels ? 0 : previous[p - channels];
                int delta = filter switch
                {
                    1 => a, 2 => b, 3 => (a + b) / 2, 4 => Paeth(a,b,c),
                    _ => throw new InvalidDataException("Invalid PNG filter.")
                };
                row[p] = unchecked((byte)(row[p] + delta));
            }
            sample?.Invoke(y,row,channels);
            if (y >= shot.Y && y < shot.Y + shot.Height)
                for (int p = shot.X * channels; p < (shot.X + shot.Width) * channels; p += channels)
                {
                    int value = (54 * row[p] + 183 * row[p+1] + 19 * row[p+2]) >> 8;
                    min = Math.Min(min,value);
                    max = Math.Max(max,value);
                    sum += value;
                }
            (previous,row) = (row,previous);
        }
        if (stream.ReadByte() != -1 || max - min < 12) throw new InvalidDataException("Blank or malformed capture.");
        return new(width,height,max-min, Math.Round(sum / (double)(shot.Width * shot.Height), 2));
    }

    private static int Paeth(int a, int b, int c)
    {
        int x = Math.Abs(b-c), y = Math.Abs(a-c), z = Math.Abs(a+b-2*c);
        return x <= y && x <= z ? a : y <= z ? b : c;
    }
}
