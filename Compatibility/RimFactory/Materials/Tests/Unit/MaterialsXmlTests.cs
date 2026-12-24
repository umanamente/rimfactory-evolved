using System.Xml;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MaterialsXmlTests
{
    private static XmlElement Adapt(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        var root = document.DocumentElement;
        MaterialsXml.Adapt(root);
        var once = root.OuterXml;
        MaterialsXml.Adapt(root);
        Assert.Equal(once, root.OuterXml);
        return root;
    }

    [Theory]
    [InlineData("PRF.Materials", true)]
    [InlineData("prf.materials", true)]
    [InlineData("prf.materials.extra", false)]
    [InlineData("other.prf.materials", false)]
    [InlineData(null, false)]
    public void MatchesOnlyTheMaterialsPackage(string id, bool applies)
    {
        Assert.Equal(applies, MaterialsXml.IsMaterials(id));
    }

    [Theory]
    [InlineData("BulletImpact_Metal")]
    [InlineData("BulletImpact_Ground")]
    [InlineData("BulletImpact_Wood")]
    public void MigratesTheSoundWithoutDroppingConditions(string sound)
    {
        var defs = Adapt($"""
            <Defs><ThingDef><stuffProps>
              <soundImpactStuff MayRequire="example.mod">{sound}</soundImpactStuff>
            </stuffProps></ThingDef></Defs>
            """);
        var stuff = defs["ThingDef"]["stuffProps"];
        Assert.Null(stuff["soundImpactStuff"]);
        Assert.Equal(sound, stuff["soundImpactBullet"].InnerText);
        Assert.Equal("example.mod", stuff["soundImpactBullet"].GetAttribute("MayRequire"));
    }

    [Fact]
    public void OnlyTheGlassWallGetsWallPlacement()
    {
        var defs = Adapt("""
            <Defs>
              <ThingDef><defName>PRF_GlassWall</defName><placingDraggableDimensions>1</placingDraggableDimensions></ThingDef>
              <ThingDef><defName>Other</defName><placingDraggableDimensions>1</placingDraggableDimensions></ThingDef>
            </Defs>
            """);
        Assert.Equal("Walls", defs["ThingDef"]["drawStyleCategory"].InnerText);
        Assert.Null(defs["ThingDef"]["placingDraggableDimensions"]);
        Assert.NotNull(defs.SelectSingleNode("ThingDef[defName='Other']/placingDraggableDimensions"));
    }

    [Fact]
    public void ExistingModernFieldsWin()
    {
        var def = Adapt("""
            <Defs><ThingDef>
              <defName>PRF_GlassWall</defName>
              <placingDraggableDimensions>1</placingDraggableDimensions>
              <drawStyleCategory>Custom</drawStyleCategory>
              <stuffProps>
                <soundImpactStuff>BulletImpact_Metal</soundImpactStuff>
                <soundImpactBullet>CustomSound</soundImpactBullet>
              </stuffProps>
            </ThingDef></Defs>
            """)["ThingDef"];
        Assert.Equal("Custom", def["drawStyleCategory"].InnerText);
        Assert.Null(def["placingDraggableDimensions"]);
        Assert.Equal("<soundImpactBullet>CustomSound</soundImpactBullet>", def["stuffProps"].InnerXml);
    }

    [Theory]
    [InlineData("PRF_MaterialsRefinery", false)]
    [InlineData("PRF_T2_Stonecutter", false)]
    [InlineData("PRF_MaterialsRefinery_Gas", true)]
    public void UsesOneBillsTabIncludingInConditionalPatches(string name, bool conditional)
    {
        var def = $"""
            <ThingDef>
              <defName>{name}</defName>
              <thingClass>ProjectRimFactory.SAL3.Things.Assemblers.Building_SimpleAssembler</thingClass>
              <inspectorTabs>
                <li>ProjectRimFactory.SAL3.UI.ITab_SAL3Bills</li>
                <li>OtherTab</li>
              </inspectorTabs>
            </ThingDef>
            """;
        XmlElement Tabs(string body) => (XmlElement)Adapt(conditional
            ? $"<Patch><Operation><value>{body}</value></Operation></Patch>"
            : $"<Defs>{body}</Defs>").SelectSingleNode("//inspectorTabs");

        Assert.Equal("<li>ITab_Bills</li><li>OtherTab</li>", Tabs(def).InnerXml);
        var both = def.Replace("<inspectorTabs>", "<inspectorTabs><li>RimWorld.ITab_Bills</li>");
        Assert.Equal("<li>RimWorld.ITab_Bills</li><li>OtherTab</li>", Tabs(both).InnerXml);
    }

    [Fact]
    public void RepairsOnlyTheLegacyLampSelectorAndPreservesTheAddonsCost()
    {
        const string invalid = "/Defs/ThingDef[@defName='StandingLamp']/costList";
        const string cost = "<value><costList><PRF_Glass>3</PRF_Glass><Steel>7</Steel></costList></value>";
        var patch = Adapt($"""
            <Patch>
              <Operation Class="PatchOperationReplace"><xpath>{invalid}</xpath>{cost}</Operation>
              <Operation Class="PatchOperationRemove"><xpath>{invalid}</xpath></Operation>
              <Operation Class="PatchOperationReplace"><xpath>custom</xpath>{cost}</Operation>
            </Patch>
            """);
        Assert.Equal("/Defs/ThingDef[defName='StandingLamp']/costList", patch["Operation"]["xpath"].InnerText);
        Assert.Equal(cost, patch["Operation"]["value"].OuterXml);
        Assert.Equal(invalid, patch.SelectSingleNode("Operation[2]/xpath").InnerText);
        Assert.Equal("custom", patch.SelectSingleNode("Operation[3]/xpath").InnerText);
    }
}
