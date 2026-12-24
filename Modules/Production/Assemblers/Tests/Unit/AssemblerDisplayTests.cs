using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class AssemblerDisplayTests
{
    [Theory]
    [InlineData(AssemblerModel.Adaptive)]
    [InlineData(AssemblerModel.Improved)]
    public void LearningUnlocksEightDistinctSteps(AssemblerModel model)
    {
        var state = new AssemblerSignal();
        for (int level = 1; level <= 8; level++)
        {
            float threshold = level / 8f;
            state.Update(model, MathF.BitDecrement(threshold), level * 60 - 1);
            Assert.Equal(level - 1, state.Level);
            state.Update(model, threshold, level * 60);
            Assert.Equal(level, state.Level);
        }
        Assert.Equal(0, state.Sweep(480));
        state.Update(model, .99986f, 501);
        Assert.Equal(8, state.Level);
        Assert.Equal(.5f, state.Sweep(501));
        state.Update(model, 1, 522);
        Assert.Equal(1, state.Sweep(522));
        state.Update(model, .999f, 950);
        Assert.Equal(7, state.Level);
        state.Update(model, 1, 960);
        Assert.Equal(0, state.Sweep(960));
    }

    [Fact]
    public void RestoringAMasteredRecipeShowsTheFinalColorImmediately()
    {
        var state = new AssemblerSignal();
        state.Update(AssemblerModel.Improved, 1, 42);
        Assert.Equal(8, state.Level);
        Assert.Equal(1, state.Sweep(42));
    }

    [Fact]
    public void ArrowsFollowEffectiveSpeedIncludingPowerChanges()
    {
        var state = new AssemblerSignal();
        foreach (var (speed, count) in new (float, int)[]
                 { (0,0), (3,1), (5.99f,1), (6,2), (9.99f,2), (10,3), (12.5f,3),
                   (15,4), (19.999f,4), (20,5), (19.998f,5), (10,3), (3,1), (float.NaN,0) })
        {
            state.Update(AssemblerModel.Overclocked, speed, 100);
            Assert.Equal(count, state.Level);
        }
    }

    [Fact]
    public void AllFiveDisplaysHaveMatchingSpritesAndConstructionIcons()
    {
        string root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Assemblers.xml")).Root;
        var group = defs.Elements("DesignatorDropdownGroupDef").Single(g => (string)g.Element("defName") == "PRF_AssemblerGroup");
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        var machines = defs.Elements("ThingDef").Where(x => (string)x.Element("designatorDropdown") == "PRF_AssemblerGroup").ToArray();
        Assert.Equal(5, machines.Length);
        void Exists(string path) => Assert.True(File.Exists(Path.Combine(root, "Textures", path + ".png")), path);
        foreach (var (id, model) in new[]
        {
            ("PRF_TypeOneAssembler_I", AssemblerModel.Universal),
            ("PRF_TypeTwoAssembler_I", AssemblerModel.Adaptive),
            ("PRF_TypeTwoAssembler_II", AssemblerModel.Improved),
            ("PRF_TypeTwoAssembler_III", AssemblerModel.Overclocked),
            ("PRF_RecipeDatabase", AssemblerModel.Database)
        })
        {
            var def = machines.Single(x => (string)x.Element("defName") == id);
            var comp = def.Element("comps").Elements("li").Single(c =>
                (string)c.Attribute("Class") == "ProjectRimFactory.SAL3.Things.Assemblers.CompProperties_AssemblerDisplay");
            Assert.Equal(model.ToString(), (string)comp.Element("model"));
            var texture = def.Element("graphicData").Element("texPath").Value;
            if (model == AssemblerModel.Database)
                foreach (var side in new[] { "north", "east", "south" }) Exists(texture + "_" + side);
            else
            {
                Exists(texture);
                Assert.Equal("false", def.Descendants("drawStatus").Single().Value);
            }
            Assert.Equal($"SAL3/Displays/{model}Icon", (string)def.Element("uiIconPath"));
            Exists(def.Element("uiIconPath").Value);
        }

        Exists("SAL3/Displays/Catalog");
        foreach (var (name, count) in new[] { ("Crystal", 8), ("Network", 8), ("Speed", 5) })
            for (int i = 1; i <= count; i++) Exists($"SAL3/Displays/{name}{i}");

        var shader = XDocument.Load(Path.Combine(root, "Defs/ShaderDefs/Assemblers.xml"));
        Assert.Equal("Map/RFE_AssemblerDisplay", shader.Descendants("shaderPath").Single().Value);
        Assert.True(File.Exists(Path.Combine(root, "Shaders/Map", shader.Descendants("fragmentShaderFileName").Single().Value)));
    }
}
