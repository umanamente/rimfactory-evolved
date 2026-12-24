using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MasonRecipeTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    [Fact]
    public void MasonAdvertisesSingleChunkRecipesToWorktableMenus()
    {
        var buildings = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Industry.xml"));
        var mason = buildings.Root.Elements("ThingDef").Single(t => (string)t.Element("defName") == "PRF_StoneWorks");
        string[] stones = ["Any", "Sandstone", "Granite", "Limestone", "Slate", "Marble"];
        var recipes = mason.Element("recipes").Elements("li");
        Assert.Equal(stones.Select(s => "Make_StoneBlocks" + s),
            recipes.Where(r => r.Attribute("MayRequire") == null).Select(r => r.Value));
        var optional = Assert.Single(recipes, r => r.Attribute("MayRequire") != null);
        Assert.Equal("Ludeon.RimWorld.Odyssey", (string)optional.Attribute("MayRequire"));
        Assert.Equal("Make_StoneBlocksVacstone", optional.Value);
        Assert.Equal("TableStonecutter", mason.Descendants("importRecipesFrom").Single().Element("li").Value);
    }

    [Fact]
    public void OldBillsCanResolveWithoutAddingBatchesToEitherTable()
    {
        var production = XDocument.Load(Path.Combine(Root, "Defs/RecipeDefs/Recipes_Production.xml"));
        var recipes = production.Root.Elements("RecipeDef").ToDictionary(r => r.Element("defName").Value);
        string[] legacy = ["PRF_StoneBlocksAnyBulk", "PRF_SandstoneBlocksBulk", "PRF_GraniteBlocksBulk",
            "PRF_LimestoneBlocksBulk", "PRF_SlateBlocksBulk", "PRF_MarbleBlocksBulk"];
        foreach (string name in legacy)
        {
            var users = recipes[name].Element("recipeUsers");
            Assert.False((bool)users.Attribute("Inherit"));
            Assert.Empty(users.Elements());
        }
    }
}
