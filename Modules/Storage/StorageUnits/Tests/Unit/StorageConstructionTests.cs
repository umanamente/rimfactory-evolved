using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class StorageConstructionTests
{
    private static readonly string Root = typeof(StorageConstructionTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;
    private static readonly XElement[] Storage = XDocument.Load(Path.Combine(Root,
        "Defs/ThingDefs_Buildings/Buildings_Storage.xml")).Root.Elements("ThingDef").ToArray();

    [Theory]
    [InlineData("PRF_WoodCrate_I", "RFE_Crate")]
    [InlineData("PRF_WoodCrate_II", "RFE_Crate")]
    [InlineData("PRF_SteelCrate_I", "RFE_Crate")]
    [InlineData("PRF_SteelCrate_II", "RFE_Crate")]
    [InlineData("PRF_DigitalStorageUnit_I", "RFE_DigitalStorage")]
    [InlineData("PRF_ColdStorageUnit_I", "RFE_Archive")]
    [InlineData("PRFCoolDSU", "RFE_RefrigeratedStorage")]
    public void ConstructionUsesNativeStorageTabs(string name, string tag)
    {
        CheckStorage(Storage.Single(x => (string)x.Element("defName") == name), tag);
    }

    [Theory]
    [InlineData("RimFridge.xml")]
    [InlineData("SimpleFridge.xml")]
    public void AFridgeModReplacesTheCoolerOfBothBuildings(string file)
    {
        const string cooler = "ProjectRimFactory.Storage.CompProperties_StorageCooler";
        string xpath = XDocument.Load(Path.Combine(Root, "Patches/Fridge", file)).Descendants("xpath")
            .Select(x => x.Value).Single(x => x.Contains(cooler));
        foreach (string name in new[] { "PRFCoolDSU", "PRF_IOPort_IFridge" })
        {
            Assert.Contains(Storage.Single(x => (string)x.Element("defName") == name).Element("comps").Elements("li"),
                c => (string)c.Attribute("Class") == cooler);
            Assert.Contains($"defName=\"{name}\"", xpath);
        }
    }

    private static void CheckStorage(XElement def, string tag)
    {
        var parent = Storage.SingleOrDefault(x => (string)x.Attribute("Name") == (string)def.Attribute("ParentName"));
        var building = def.Element("building");
        Assert.Equal("Blueprint_Storage", (string)(building.Element("blueprintClass") ??
            parent?.Element("building")?.Element("blueprintClass")));
        Assert.Equal(tag, (string)building.Element("storageGroupTag"));
        Assert.Contains((def.Element("inspectorTabs") ?? parent?.Element("inspectorTabs")).Elements("li"),
            tab => tab.Value == "ITab_Storage");
        Assert.NotNull(building.Element("defaultStorageSettings"));
    }
}
