using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FuelHoseTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void DispenserKeepsItsFootprintAndHasAnIndependentConstructionIcon()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml"));
        var fuel = defs.Root.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_FuelingMachine");
        Assert.Equal("(1,1)", (string)fuel.Element("size"));
        Assert.Equal("Rare", (string)fuel.Element("tickerType"));
        var graphic = fuel.Element("graphicData");
        Assert.Equal("Graphic_Multi", (string)graphic.Element("graphicClass"));
        Assert.Equal("(1.4)", (string)graphic.Element("drawSize"));
        Assert.Equal("Industry/FuelingMachineIcon", (string)fuel.Element("uiIconPath"));
        Assert.True(File.Exists(Path.Combine(Root, "Textures", fuel.Element("uiIconPath").Value + ".png")));
        foreach (string suffix in new[] { "_north", "_east", "_south", "_west" })
            Assert.True(File.Exists(Path.Combine(Root, "Textures", graphic.Element("texPath").Value + suffix + ".png")));
    }

    [Fact]
    public void EachHoseFollowsTheGlassAndEndsAtTheFacingEdge()
    {
        using var file = File.OpenRead(Path.Combine(TestPaths.SourceRoot, "Modules/Industry/Fueling/Graphics/Models/FuelHose.mesh"));
        using var reader = new BinaryReader(file);
        Vector2 ReadPoint() => new(reader.ReadSingle(), reader.ReadSingle());
        var directions = new[] { Vector2.UnitY, Vector2.UnitX, -Vector2.UnitY, -Vector2.UnitX };
        int pairs = (int)(file.Length / (directions.Length * 6 * sizeof(float)));
        Assert.True(pairs > 2);
        foreach (var direction in directions)
        {
            float previous = -1;
            Vector2 end = default;
            for (int i = 0; i < pairs; i++)
            {
                var left = ReadPoint();
                float distance = reader.ReadSingle();
                var right = ReadPoint();
                Assert.Equal(distance, reader.ReadSingle());
                Assert.InRange(Vector2.Distance(left, right), .2219f, .2221f);
                if (i == 0) Assert.Equal(0f, distance);
                Assert.True(distance > previous);
                previous = distance;
                end = (left + right) * .5f;
            }
            Assert.InRange(previous, .94f, .99f);
            Assert.InRange(Vector2.Dot(end, direction), .42f, .51f);
        }
        Assert.Equal(file.Length, file.Position);
    }
}
