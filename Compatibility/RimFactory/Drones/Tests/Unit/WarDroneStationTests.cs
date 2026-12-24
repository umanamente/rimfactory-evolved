using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.XPath;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WarDroneStationTests
{
    [Theory]
    [InlineData("WarDroneStation", "PRF_DroneModule", true, 20)]
    [InlineData("OtherStation", "PRF_DroneModule", true, 20, 10)]
    [InlineData("WarDroneStation", "OtherFuel", true, 20, 10)]
    [InlineData("WarDroneStation", "PRF_DroneModule", false, 10)]
    public void OnlyTheRedundantModuleStoreIsRemoved(string name, string item, bool inherit, params int[] expected)
    {
        var root = typeof(WarDroneStationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Drones.xml"));
        var parent = defs.XPathSelectElement("Defs/ThingDef[@Name='PRF_DroneStationBase']");
        var station = XElement.Parse($"""
            <ThingDef ParentName="PRF_DroneStationBase">
              <defName>{name}</defName>
              <comps>
                <li Class="CompProperties_Power"/>
                <li Class="CompProperties_Refuelable">
                  <fuelCapacity>10</fuelCapacity>
                  <fuelFilter><thingDefs><li>{item}</li></thingDefs></fuelFilter>
                  <initialConfigurableTargetFuelLevel>1</initialConfigurableTargetFuelLevel>
                </li>
              </comps>
            </ThingDef>
            """);
        if (!inherit) station.Element("comps").SetAttributeValue("Inherit", "False");
        defs.Root.Add(station);

        var patch = Path.Combine(root, "Compatibility/Drones/Patches/WarDroneStation.xml");
        if (File.Exists(patch))
        {
            var operation = XDocument.Load(patch).Root.Element("Operation");
            Assert.Equal("PatchOperationRemove", (string)operation.Attribute("Class"));
            defs.XPathSelectElements(operation.Element("xpath").Value).Remove();
        }

        const string fuel = "comps/li[@Class='CompProperties_Refuelable']";
        var stores = station.XPathSelectElements(fuel);
        if (inherit) stores = parent.XPathSelectElements(fuel).Concat(stores);
        Assert.Equal(expected, stores.Select(s => (int)s.Element("fuelCapacity")));
        Assert.NotNull(station.XPathSelectElement("comps/li[@Class='CompProperties_Power']"));
    }
}
