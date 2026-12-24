using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class StorageAppearanceTests
{
    [Fact]
    public void NewArchivesUseBlueWithoutRemovingTheOtherChoices()
    {
        Assert.Equal([0x548DFF], new StorageAppearance(StorageDisplayKind.Archive).Colors);
        Assert.Equal(9, StorageAppearance.Palette.Select(choice => choice.Rgb).Distinct().Count());
    }

    [Theory]
    [InlineData(StorageDisplayKind.Digital)]
    [InlineData(StorageDisplayKind.Archive)]
    [InlineData(StorageDisplayKind.Refrigerated)]
    public void WholeStorageColorReplacesEverySlotAndKeepsEffects(StorageDisplayKind kind)
    {
        var style = new StorageAppearance(kind)
        {
            Frost = false, Icicles = true, Light = false, Density = 12, Length = 73, Brightness = 4
        };
        var original = style.Colors.ToArray();
        Assert.Equal(kind == StorageDisplayKind.Archive, style.HasUniformColor(original[0]));
        Assert.Equal(original, style.Colors);
        foreach (var (rgb, _) in StorageAppearance.Palette)
        {
            style.SetColor(-1, rgb);
            Assert.True(style.HasUniformColor(rgb));
            Assert.All(style.Colors, c => Assert.Equal(rgb, c));
            style.SetColor(style.Colors.Length - 1, 0x112233);
            Assert.False(style.HasUniformColor(rgb));
        }
        Assert.Equal((false, true, false, 12, 73, 4),
            (style.Frost, style.Icicles, style.Light, style.Density, style.Length, style.Brightness));
    }

    [Theory]
    [InlineData("English")]
    [InlineData("Russian")]
    public void PaletteHasDistinctLocalizedLabels(string language)
    {
        var root = typeof(StorageAppearanceTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var catalog = XDocument.Load(Path.Combine(root, "Languages", language, "Keyed", "Storage.StorageUnits.xml")).Root;
        var labels = StorageAppearance.Palette.Select(p => (string)catalog.Element(p.LabelKey)).ToList();
        Assert.All(labels, label => Assert.False(string.IsNullOrWhiteSpace(label)));
        Assert.Equal(StorageAppearance.Palette.Length, labels.Distinct().Count());
    }

    [Theory]
    [InlineData(StorageDisplayKind.Digital, 4)]
    [InlineData(StorageDisplayKind.Archive, 1)]
    [InlineData(StorageDisplayKind.Refrigerated, 8)]
    public void CopyTakesAnIndependentSnapshot(StorageDisplayKind kind, int slots)
    {
        var source = new StorageAppearance(kind);
        Assert.Equal(slots, source.Colors.Length);
        source.SetColor(-1, 0x102030);
        source.SetColor(slots - 1, 0xFEED01);
        source.Frost = false;
        source.Density = 18;
        var clipboard = source.Snapshot();
        source.SetColor(-1, 0);
        source.Frost = true;
        var target = new StorageAppearance(kind);
        Assert.True(target.CopyFrom(clipboard));
        Assert.False(target.Frost);
        Assert.Equal(18, target.Density);
        Assert.Equal(0xFEED01, target.Colors[^1]);
        Assert.All(target.Colors.SkipLast(1), c => Assert.Equal(0x102030, c));
        target.SetColor(-1, 0xFFFFFF);
        Assert.Equal(0xFEED01, clipboard.Colors[^1]);
    }

    [Fact]
    public void WrongKindAndInvalidDataCannotCorruptOtherSlots()
    {
        var a = new StorageAppearance(StorageDisplayKind.Refrigerated);
        var defaults = a.Snapshot();
        Assert.False(a.CopyFrom(new StorageAppearance(StorageDisplayKind.Digital)));
        a.Colors[5] = -1;
        a.Colors[6] = 0x1000000;
        a.SetColor(8, 0);
        a.SetColor(0, -1);
        a.Length = -91;
        a.Brightness = 2000;
        a.Validate(defaults);
        Assert.Equal(defaults.Colors, a.Colors);
        Assert.Equal(1, a.Length);
        Assert.Equal(100, a.Brightness);
    }

    [Theory]
    [InlineData("Defs/ThingDefs_Buildings/Buildings_Storage.xml", "PRF_DigitalStorageUnit_I", "Digital", 768)]
    [InlineData("Defs/ThingDefs_Buildings/Buildings_Storage.xml", "PRF_ColdStorageUnit_I", "Archive", 10000)]
    [InlineData("Patches/Fridge/RimFridge.xml", "PRFCoolDSU", "Refrigerated", 512)]
    [InlineData("Patches/Fridge/SimpleFridge.xml", "PRFCoolDSU", "Refrigerated", 512)]
    public void DefinitionsKeepCapacityAndUseMatchingIcons(string file, string name, string kind, int capacity)
    {
        var root = typeof(StorageAppearanceTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var def = XDocument.Load(Path.Combine(root, file)).Descendants("ThingDef")
            .Single(t => t.Element("defName")?.Value == name);
        Assert.Equal(kind, def.Element("comps").Elements("li").Single(c =>
            (string)c.Attribute("Class") == "ProjectRimFactory.Storage.CompProperties_StorageDisplay").Element("kind").Value);
        Assert.Equal(capacity, (int)def.Descendants("limit").Single());
        Assert.Equal("(3,3)", def.Element("size").Value);
        Assert.Equal("Storage/" + kind + "Icon", def.Element("uiIconPath").Value);
        Assert.True(File.Exists(Path.Combine(root, "Textures", def.Element("uiIconPath").Value + ".png")));
        Assert.Equal("PRF_IoGroup", def.Element("designatorDropdown").Value);
        var group = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml"))
            .Descendants("DesignatorDropdownGroupDef").Single(t => t.Element("defName")?.Value == "PRF_IoGroup");
        Assert.Equal("Placed", group.Element("iconSource").Value);
    }
}
