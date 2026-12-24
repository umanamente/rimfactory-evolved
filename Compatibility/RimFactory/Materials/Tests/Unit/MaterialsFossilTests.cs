using System.Xml;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MaterialsFossilTests
{
    [Theory]
    [InlineData("PRF_Fossil", "ResourceBase", "", false)]
    [InlineData("PRF_Fossil", "ResourceBase", "<smeltProducts><Steel>1</Steel></smeltProducts>", true)]
    [InlineData("PRF_Fossil", "ResourceBase", "<costList><Steel>2</Steel></costList>", true)]
    [InlineData("PRF_Fossil", "ResourceBase", "<stuffProps />", true)]
    [InlineData("PRF_Fossil", "ResourceBase", "<stuffCategories><li>Metallic</li></stuffCategories>", true)]
    [InlineData("PRF_Fossil", "OtherBase", "", true)]
    [InlineData("Other", "ResourceBase", "", true)]
    public void DisablesSmeltingOnlyForLegacyFossilWithoutReturns(
        string name, string parent, string fields, bool expected)
    {
        var document = new XmlDocument();
        document.LoadXml($"""
            <Defs><ThingDef ParentName="{parent}">
              <defName>{name}</defName>
              <burnableByRecipe>false</burnableByRecipe>
              <smeltable>true</smeltable>
              {fields}
            </ThingDef></Defs>
            """);
        var root = document.DocumentElement;
        MaterialsXml.Adapt(root);

        var def = root["ThingDef"];
        Assert.Equal(expected, bool.Parse(def["smeltable"].InnerText));
        Assert.Equal("false", def["burnableByRecipe"].InnerText);
        if (!expected)
            Assert.Null(def["smeltProducts"]);
    }
}
