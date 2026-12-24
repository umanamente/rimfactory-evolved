using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class SushiPatchTests
{
    [Fact]
    public void SushiPatchUsesCurrentRecipesAtEachCookerTier()
    {
        string root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ModRoot").Value;
        var patch = XDocument.Load(Path.Combine(root, "Patches/Food_Patches/Sushi.xml"));
        var findMod = patch.Root.Element("Operation");
        Assert.Equal("PatchOperationFindMod", (string)findMod.Attribute("Class"));
        Assert.Equal("Vanilla Cooking Expanded - Sushi", (string)findMod.Element("mods").Element("li"));
        var additions = findMod.Element("match").Element("operations").Elements("li").ToArray();
        string[] RecipesFor(string building) => additions
            .Single(op => (string)op.Element("xpath") == $"/Defs/ThingDef[defName = \"{building}\"]/recipes")
            .Element("value").Elements("li").Select(li => li.Value).ToArray();
        string[] basic = ["VCE_CookSushi_Simple", "VCE_CookSushi_Simple_Bulk", "VCE_CookSushi_Fine", "VCE_CookSushi_Fine_Bulk"];
        Assert.Equal(basic, RecipesFor("PRF_SelfCookerII"));
        Assert.Equal(basic.Concat(["VCE_CookSushi_Lavish", "VCE_CookSushi_Lavish_Bulk", "VCE_CookSushi_Gourmet"]),
            RecipesFor("PRF_SelfCookerIII"));
        Assert.Equal(new[] { "VCE_MakeHumanSurimi" }, RecipesFor("PRF_SelfPrepper"));
    }
}
