using System.Xml;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MaterialsConcreteTests
{
    [Fact]
    public void OnlyLegacyConcreteInheritsTheFactoryFloorTexture()
    {
        var document = new XmlDocument();
        document.LoadXml("""
            <Defs>
              <TerrainDef ParentName="PRF_ConcreteFloorBase">
                <defName>PRF_ConcreteBlue</defName>
                <texturePath>Misc/Concrete</texturePath>
                <color>(114,149,166)</color>
              </TerrainDef>
              <TerrainDef ParentName="PRF_ConcreteFloorBase"><texturePath>Custom/Blue</texturePath></TerrainDef>
              <TerrainDef ParentName="OtherFloor"><texturePath>Misc/Concrete</texturePath></TerrainDef>
            </Defs>
            """);
        var defs = document.DocumentElement;
        MaterialsXml.Adapt(defs);

        var blue = defs["TerrainDef"];
        Assert.Null(blue["texturePath"]?.InnerText);
        Assert.Equal("PRF_ConcreteFloorBase", blue.GetAttribute("ParentName"));
        Assert.Equal("PRF_ConcreteBlue", blue["defName"].InnerText);
        Assert.Equal("(114,149,166)", blue["color"].InnerText);
        Assert.Equal("Custom/Blue", defs.SelectSingleNode("TerrainDef[2]/texturePath").InnerText);
        Assert.Equal("Misc/Concrete", defs.SelectSingleNode("TerrainDef[3]/texturePath").InnerText);
    }
}
