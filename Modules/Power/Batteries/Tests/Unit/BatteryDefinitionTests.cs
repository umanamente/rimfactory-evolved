using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class BatteryDefinitionTests
{
    private static XElement Load(string path)
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        return XDocument.Load(Path.Combine(root, "Defs", path)).Root;
    }

    [Theory]
    [InlineData(4, "Enhanced", 750, 0.5, true, true)]
    [InlineData(16, "Large", 1200, 0.5, true, true)]
    [InlineData(64, "VeryLarge", 2000, 0.9, false, true)]
    [InlineData(256, "VeryLarge", 2000, 1.0, false, false)]
    public void StorageAndUnlocksMatchSavedBuildings(int size, string tier, int points,
        double efficiency, bool rain, bool breakdown)
    {
        var buildings = Load("ThingDefs_Buildings/Buildings_Batteries.xml");
        var tech = Load("ResearchProjectDefs/ResearchProjects_Batteries.xml");
        var building = buildings.Elements("ThingDef").Single(x => (string)x.Element("defName") == $"PRF_{size}k_Battery");
        var research = $"PRF_{tier}Batteries";
        Assert.Equal(research, building.Element("researchPrerequisites").Elements().Single().Value);
        Assert.Equal(points, (int)tech.Elements().Single(x => (string)x.Element("defName") == research).Element("baseCost"));
        var comps = building.Element("comps").Elements().ToArray();
        var cell = comps.Single(x => (string)x.Attribute("Class") == "CompProperties_Battery");
        Assert.Equal(size * 1000, (int)cell.Element("storedEnergyMax"));
        Assert.Equal(efficiency, (double)cell.Element("efficiency"));
        Assert.Equal(rain, (bool)cell.Element("shortCircuitInRain"));
        Assert.Equal(breakdown, comps.Any(x => (string)x.Attribute("Class") == "CompProperties_Breakdownable"));
        Assert.Equal($"Battery{size}k", comps.Single(x => x.Element("batterySize") != null).Element("batterySize").Value);
        Assert.Equal("Placed", buildings.Element("DesignatorDropdownGroupDef").Element("iconSource").Value);
    }
}
