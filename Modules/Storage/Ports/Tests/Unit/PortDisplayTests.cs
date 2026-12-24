using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class PortDisplayTests
{
    private static readonly string Root = typeof(PortDisplayTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(a => a.Key == "ModRoot").Value;

    private static void Texture(string path) =>
        Assert.True(File.Exists(Path.Combine(Root, "Textures", path + ".png")), path);

    [Theory]
    [InlineData(StorageDisplayKind.Digital, 0xECC077)]
    [InlineData(StorageDisplayKind.Archive, 0x548DFF)]
    [InlineData(StorageDisplayKind.Refrigerated, 0x81C1ED)]
    public void PortColorFollowsTheFirstPhysicalSlotAndPastedPalettes(StorageDisplayKind kind, int initial)
    {
        var appearance = new StorageAppearance(kind);
        Assert.Equal(initial, appearance.PortColor);
        appearance.SetColor(-1, 0x7CDDCC);
        Assert.Equal(0x7CDDCC, appearance.PortColor);
        appearance.SetColor(0, 0x234567);
        if (appearance.Colors.Length > 1) appearance.SetColor(1, 0xFF8811);
        Assert.Equal(0x234567, appearance.PortColor);
        var source = new StorageAppearance(kind);
        source.SetColor(0, 0x123456);
        Assert.True(appearance.CopyFrom(source));
        Assert.Equal(0x123456, appearance.PortColor);
    }

    [Theory]
    [InlineData("Defs/ThingDefs_Buildings/Buildings_Storage.xml", "PRF_IOPort_I", "IO_Port")]
    [InlineData("Defs/ThingDefs_Buildings/Buildings_Storage.xml", "PRF_IOPort_II", "IO_Advanced")]
    [InlineData("Defs/ThingDefs_Buildings/Buildings_Storage.xml", "PRF_IOPPusher_I", "IO_Pusher")]
    [InlineData("Patches/Fridge/RimFridge.xml", "PRF_IOPort_IFridge", "IO_Fridge")]
    [InlineData("Patches/Fridge/SimpleFridge.xml", "PRF_IOPort_IFridge", "IO_Fridge")]
    public void PortsKeepTheirPlacementGroupAndHaveMatchingTextures(string file, string id, string art)
    {
        var def = XDocument.Load(Path.Combine(Root, file)).Descendants("ThingDef")
            .Single(t => t.Element("defName")?.Value == id);
        Assert.Equal("RealtimeOnly", def.Element("drawerType").Value);
        Assert.Equal("PRF_IoGroup", def.Element("designatorDropdown").Value);
        string path = "Storage/" + art;
        Assert.Equal(path + "Icon", def.Element("uiIconPath").Value);
        Texture(path + "Icon");
        var graphic = def.Element("graphicData");
        Assert.Equal(path, graphic.Element("texPath").Value);
        Assert.Equal("CutoutComplex", graphic.Element("shaderType").Value);
        if (art != "IO_Fridge")
            Texture(art == "IO_Advanced" ? "Storage/PortBandSplit" : "Storage/PortBand");
        if (art == "IO_Pusher")
        {
            Assert.Equal("Graphic_Multi", graphic.Element("graphicClass").Value);
            foreach (var side in new[] { "_north", "_east", "_south", "_west" })
            {
                Texture(path + side);
                Texture(path + side + "m");
            }
            Texture("Storage/PortPiston");
            Texture("Storage/PortRod");
            Texture("Storage/PortArrow");
            Texture("Storage/PortRectTray");
            return;
        }
        Texture(path);
        Texture(path + "_m");
        if (art == "IO_Fridge")
        {
            Texture("Storage/PortGlass");
            Texture("Storage/PortCold");
            return;
        }
        Texture("Storage/PortInMark");
        Texture("Storage/PortOutMark");
        Texture("Storage/PortIntake");
        Texture("Storage/PortOutlet");
        Assert.Equal("(221, 131, 237, 255)", def.Descendants("inColor").Single().Value);
        Assert.Equal("(85, 157, 255, 255)", def.Descendants("outColor").Single().Value);
    }
}
