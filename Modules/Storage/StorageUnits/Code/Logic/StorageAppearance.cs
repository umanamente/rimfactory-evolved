using System;

namespace ProjectRimFactory.Storage;

public enum StorageDisplayKind
{
    Digital,
    Archive,
    Refrigerated
}

// Only cosmetic data. Physical slots are indexed top to bottom, left to right.
// They retain their colors even while the corresponding rows are empty.
internal sealed class StorageAppearance
{
    internal const int Blue = 0x548DFF;
    private const int Sky = 0x81C1ED, Mint = 0x7CDDCC, Green = 0x97DA86, Amber = 0xECC077,
        Coral = 0xEE917E, Pink = 0xEC9EC5, Lilac = 0xBFA4F5, White = 0xDEDFD8;
    internal static readonly (int Rgb, string LabelKey)[] Palette =
    [
        (Blue, "RFE_DisplayBlue"), (Sky, "RFE_DisplaySky"), (Mint, "RFE_DisplayMint"),
        (Green, "RFE_DisplayGreen"), (Amber, "RFE_DisplayAmber"), (Coral, "RFE_DisplayCoral"),
        (Pink, "RFE_DisplayPink"), (Lilac, "RFE_DisplayLilac"), (White, "RFE_DisplayWhite")
    ];

    internal StorageDisplayKind Kind { get; }
    internal int[] Colors { get; }
    // The top cassette, archive pixels or upper-left brick identifies the link, even when empty.
    internal int PortColor => Colors[0];
    internal bool Frost = true, Icicles = true, Light = true;
    internal int Density = 66, Length = 52, Brightness = 32;

    internal StorageAppearance(StorageDisplayKind kind)
    {
        Kind = kind;
        Colors = kind switch
        {
            StorageDisplayKind.Digital => [Amber, Mint, Coral, Lilac],
            StorageDisplayKind.Archive => [Blue],
            StorageDisplayKind.Refrigerated => [Sky, Lilac, Amber, Coral, Green, White, Mint, Pink],
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    internal bool HasUniformColor(int rgb) => Array.TrueForAll(Colors, color => color == rgb);

    internal void SetColor(int slot, int rgb)
    {
        if ((uint)rgb > 0xffffff) return;
        if (slot == -1) Array.Fill(Colors, rgb);
        else if ((uint)slot < Colors.Length) Colors[slot] = rgb;
    }

    internal void Validate(StorageAppearance defaults)
    {
        for (int i = 0; i < Colors.Length; i++)
            if ((uint)Colors[i] > 0xffffff) Colors[i] = defaults.Colors[i];
        Density = Math.Clamp(Density, 1, 100);
        Length = Math.Clamp(Length, 1, 100);
        Brightness = Math.Clamp(Brightness, 1, 100);
    }

    internal bool CopyFrom(StorageAppearance source)
    {
        if (source == null || Kind != source.Kind) return false;
        source.Colors.CopyTo(Colors, 0);
        Frost = source.Frost;
        Icicles = source.Icicles;
        Light = source.Light;
        Density = source.Density;
        Length = source.Length;
        Brightness = source.Brightness;
        return true;
    }

    internal StorageAppearance Snapshot()
    {
        var result = new StorageAppearance(Kind);
        result.CopyFrom(this);
        return result;
    }
}
