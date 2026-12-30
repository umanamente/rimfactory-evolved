using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProjectRimFactory.Skins.Layout;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MachineLayoutTests
{
    private static readonly string[] Parts = ["screen"], Values = ["progress", "timeleft", "product", "stored", "capacity"];

    // A published pack with everything that format 1 has. Later versions must read it in the same way, so do not edit it.
    private const string Format1 = """
        <Machine>
          <hide>screen</hide>
          <layers>
            <picture>
              <source>{product}</source> <area>30 20 40 40</area> <rotate>{progress}*3.6</rotate> <when>working</when>
            </picture>
            <picture>
              <source>Bar.png</source> <area>20 80 60 5</area> <fit>stretch</fit> <visible>0 0 {progress} 100</visible>
              <color>#ff8800</color> <opacity>50+{progress}/2</opacity> <side>north south</side>
            </picture>
            <picture> <mask>Ring</mask> <reveal>{progress}</reveal> </picture>
            <text>
              <text>{progress}% of {timeleft} s</text> <area>10 60 80 15</area> <font>VT323</font> <align>right</align>
            </text>
          </layers>
        </Machine>
        """;

    private static MachineLayout Read(string xml) => new(xml, Parts, Values);
    private static PackFont Font(string name)
    {
        using var file = File.OpenRead(Path.Combine(TestPaths.SourceRoot, "Core/Graphics/Fonts", name + PackFont.Extension));
        return new PackFont(file);
    }

    [Fact]
    public void Format1KeepsItsMeaning()
    {
        var layout = Read(Format1);
        Assert.Empty(layout.Problems);
        Assert.Equal(["screen"], layout.Hidden);
        Assert.Equal([LayerKind.Picture, LayerKind.Picture, LayerKind.Picture, LayerKind.Text], layout.Layers.Select(l => l.Kind));
        var (product, bar, ring, text) = (layout.Layers[0], layout.Layers[1], layout.Layers[2], layout.Layers[3]);
        Assert.Equal(new Linear(0, 3.6f, "progress"), product.Numbers("rotate")[0]);
        Assert.True(product.Has("when", "working") && !product.Has("when", "idle"));
        Assert.Equal("contain", product["fit"]);
        Assert.Equal([new(0), new(0), new(0, 1, "progress"), new(100)], bar.Numbers("visible"));
        Assert.Equal(new Linear(50, .5f, "progress"), bar.Numbers("opacity")[0]);
        Assert.Equal((255, 136, 0), bar.Color);
        Assert.False(bar.Has("side", "east"));
        Assert.Equal([new(0), new(0), new(100), new(100)], ring.Numbers("area"));
        Assert.True(ring.Has("when", "idle") && ring.Has("when", "problem") && !ring.Has("when", "off") && !ring.Has("when", "broken"));
        Assert.Equal("right", text["align"]);
    }

    [Theory]
    [InlineData("5", 5, 0)]
    [InlineData("-.5", -.5, 0)]
    [InlineData("100-{progress}", 100, -1)]
    [InlineData("{progress}*0.6+20", 20, .6)]
    [InlineData("10*2/4+{progress}/2-1", 4, .5)]
    [InlineData("{progress}+{progress}", 0, 2)]
    public void NumbersAreLinear(string text, float start, float factor)
    {
        var number = Linear.Parse(text);
        Assert.Equal((start, factor), (number.Base, number.Factor));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("1/0")]
    [InlineData("5{progress}")]
    [InlineData("1/{progress}")]
    [InlineData("{progress}*{progress}")]
    [InlineData("{progress}+{charge}")]
    [InlineData("2*")]
    public void OtherFormulasAreRefused(string text) => Assert.Throws<FormatException>(() => Linear.Parse(text));

    [Theory]
    [InlineData("<Machine><sound>x</sound></Machine>", "<sound> is not known", 0)]
    [InlineData("<Machine><hide>door</hide></Machine>", "no part \"door\"", 0)]
    [InlineData("<Machine><sockets>95 50</sockets></Machine>", "<sockets> needs 3 numbers", 0)]
    [InlineData("<Machine><sockets>95 50 170</sockets></Machine>", "<sockets> needs 3 numbers", 0)]
    [InlineData("<Machine><sockets>95 50 {progress}</sockets></Machine>", "<sockets> needs 3 numbers", 0)]
    [InlineData("<Machine><layers><movie/></layers></Machine>", "not a kind of layer", 0)]
    [InlineData("<Machine><layers><picture><sparkle>1</sparkle></picture></layers></Machine>", "<sparkle> is not known", 1)]
    [InlineData("<Machine><layers><picture><source>{charge}</source></picture></layers></Machine>", "{charge} cannot be used", 0)]
    [InlineData("<Machine><layers><picture><source>../a</source></picture></layers></Machine>", "without a folder", 0)]
    [InlineData("<Machine><layers><picture><area>1 2 3</area></picture></layers></Machine>", "needs 4 numbers", 1)]
    [InlineData("<Machine><layers><picture><opacity>200</opacity></picture></layers></Machine>", "from 0 to 100", 1)]
    [InlineData("<Machine><layers><picture><reveal>{timeleft}</reveal></picture></layers></Machine>", "{timeleft} cannot be used", 1)]
    [InlineData("<Machine><layers><picture><color>red</color></picture></layers></Machine>", "#ff8800", 1)]
    [InlineData("<Machine><layers><picture><when>asleep</when></picture></layers></Machine>", "cannot be \"asleep\"", 1)]
    [InlineData("<Machine><layers><text><text>{magic}</text></text></layers></Machine>", "{magic} cannot be used", 0)]
    [InlineData("<Machine><layers><text><text>{turn}</text></text></layers></Machine>", "{turn} cannot be used", 0)]
    [InlineData("<Machine><layers><picture><area>{swing} 0 {progress} 5</area></picture></layers></Machine>", "one value for left and width", 1)]
    [InlineData("<Machine><layers><text/></layers></Machine>", "<text> is missing", 0)]
    [InlineData("<Machine><layers>", "layers", 0)]
    public void AWrongEntryIsLeftOutWithAMessage(string xml, string message, int layers)
    {
        var layout = Read(xml);
        Assert.Contains(layout.Problems, p => p.Contains(message));
        Assert.Equal(layers, layout.Layers.Count);
    }

    [Fact]
    public void AnItemIsShownWithoutItsEmptyEdge()
    {
        byte[] alpha =
        [
            0, 0, 0, 0,
            0, 9, 255, 0,
            0, 200, 0, 0
        ];
        Assert.Equal((1, 1, 2, 2), OpaqueArea.Of(alpha, 4, 3));
        Assert.Null(OpaqueArea.Of(new byte[12], 4, 3));
        Assert.Null(OpaqueArea.Of([255, 255], 2, 1));
    }

    [Fact]
    public void APackPlacesTheSockets()
    {
        Assert.Null(Read(Format1).Sockets);
        var layout = Read("<Machine><sockets>95 50 69.5</sockets></Machine>");
        Assert.Empty(layout.Problems);
        Assert.Equal((95, 50, 69.5f), layout.Sockets);
    }

    [Fact]
    public void DefaultsPassTheirOwnCheck()
    {
        foreach (var kind in new[] { LayerKind.Picture, LayerKind.Text })
        {
            var written = LayerProperties.For(kind).Where(p => p.Default != "").Select(p => $"<{p.Name}>{p.Default}</{p.Name}>");
            string name = kind.ToString().ToLowerInvariant(), main = kind == LayerKind.Text ? "<text>A</text>" : "";
            var layout = Read($"<Machine><layers><{name}>{main}{string.Concat(written)}</{name}></layers></Machine>");
            Assert.Empty(layout.Problems);
            Assert.Single(layout.Layers);
        }
    }

    [Fact]
    public void MachinesOfferOnlyKnownValues()
    {
        var offered = Directory.EnumerateFiles(Path.Combine(TestPaths.SourceRoot, "Modules"), "MachineLooks_*.xml", SearchOption.AllDirectories)
            .SelectMany(f => XDocument.Load(f).Root.Elements().Elements("values").Elements("li")).Select(e => e.Value).Distinct().ToArray();
        Assert.NotEmpty(offered);
        Assert.Empty(offered.Except(LayerProperties.Values.Select(v => v.Name)));
        // The shader cannot count more digits.
        Assert.All(LayerProperties.Values, v => Assert.Matches("^[a-z]+$", v.Name));
    }

    [Fact]
    public void TheGuideDescribesTheFormat()
    {
        string guide = File.ReadAllText(Path.Combine(TestPaths.SourceRoot, "RetexturePacks/Guide.md"));
        foreach (var p in LayerProperties.All)
        {
            string layers = p.Kinds == LayerKind.Any ? "picture, text" : p.Kinds.ToString().ToLowerInvariant();
            Assert.Contains($"| `{p.Name}` | {layers} | {(p.Default == "" ? "" : $"`{p.Default}`")} | {p.Help} |", guide);
        }
        foreach (var v in LayerProperties.Values) Assert.Contains($"| `{{{v.Name}}}` | {v.Help} |", guide);
        foreach (string state in LayerProperties.States) Assert.Contains($"`{state}`", guide);
        Assert.Contains($"Up to {MachineLayout.MaxLayers} layers", guide);
        var looks = Directory.EnumerateFiles(Path.Combine(TestPaths.SourceRoot, "Modules"), "MachineLooks_*.xml", SearchOption.AllDirectories);
        foreach (string part in looks.SelectMany(f => XDocument.Load(f).Descendants("parts").Elements("li")).Select(e => e.Value).Distinct())
            Assert.Contains($"| `{part}` |", guide);
        var example = Regex.Match(guide, "<Machine>.*?</Machine>", RegexOptions.Singleline).Value;
        Assert.Empty(new MachineLayout(example, ["animation"], Values).Problems);
    }

    [Theory]
    [InlineData("Rubik", true)]
    [InlineData("Oswald", true)]
    [InlineData("JetBrainsMono", true)]
    [InlineData("VT323", false)]
    public void SuppliedFontsCoverTheirLetters(string name, bool cyrillic)
    {
        var font = Font(name);
        Assert.All("ABCxyz 0123456789.,:%-+/éüßłčñ", c => Assert.True(font.Has(c), c.ToString()));
        Assert.Equal(cyrillic, "Привет, ёжик".All(font.Has));
    }

    [Fact]
    public void ARunningNumberKeepsItsPlaces()
    {
        var font = Font("Rubik");
        var text = new TextTemplate("Done {progress}% in {timeleft} s", font);
        Assert.Equal(["progress", "timeleft"], text.Names);
        Assert.Equal("", text.Missing);
        Assert.Equal(text.Width * text.Height, text.Pixels.Length);
        // The words and every digit have ink, with empty columns between them.
        float left = TextTemplate.Gap;
        foreach (float width in text.Words.Concat(Enumerable.Repeat(text.Digit, 10)).Append(text.Point))
        {
            Assert.True(Ink(text, left, width) > 127);
            left += width + TextTemplate.Gap;
        }
        Assert.Equal(text.Width, left);
        Assert.Equal("漢", new TextTemplate("漢 5", font).Missing);
        Assert.Equal(text.Words.Sum() + 3 * text.Digit + 3 * text.Digit + text.Point, text.Widest((3, false), (2, true)), 3);
    }

    private static int Ink(TextTemplate text, float left, float width) =>
        Enumerable.Range((int)left, (int)width).SelectMany(x => Enumerable.Range(0, text.Height).Select(y => text.Pixels[y * text.Width + x])).Max();

    // The gears of a machine with three drawn sides need more layers than one side shows.
    [Fact]
    public void TheLimitCountsLayersThatShowTogether()
    {
        string Layers(int count, string side) => string.Concat(Enumerable.Repeat($"<picture><side>{side}</side></picture>", count));
        Assert.Empty(Read($"<Machine><layers>{Layers(10, "north")}{Layers(10, "east")}</layers></Machine>").Problems);
        var full = Read($"<Machine><layers>{Layers(10, "north")}{Layers(1, "north east")}{Layers(1, "south")}</layers></Machine>");
        Assert.Contains("up to 10 layers", Assert.Single(full.Problems));
        Assert.Equal(11, full.Layers.Count);
    }

    [Fact]
    public void MotionsComeWithTheProgress()
    {
        const string xml = "<Machine><layers><picture><area>{swing}*0.5 {progress} 10 10</area><rotate>{turn}*3.6</rotate></picture></layers></Machine>";
        var layout = Read(xml);
        Assert.Empty(layout.Problems);
        Assert.NotEmpty(new MachineLayout(xml, Parts, ["charge"]).Problems);
        var values = LayerUniforms.For(layout.Layers[0], null, 1, 1, true, false, 1, 0).ToDictionary(v => v.Name, v => v.Value);
        Assert.Equal((2, 0, -50), (values["_AreaOf"].X, values["_AreaOf"].Y, values["_AreaLive"].X));
        Assert.Equal((1, 360), (values["_LookOf"].X, values["_LookLive"].X));
    }

    // A name that is only in one of the two files would silently have no effect.
    [Fact]
    public void ShaderKnowsEveryUniform()
    {
        string root = Path.Combine(TestPaths.SourceRoot, "Core/Graphics");
        var known = Regex.Matches(File.ReadAllText(Path.Combine(root, "Shaders/RFE_PackLayer.glsl")), @"(?:vec4|float) (_\w+);").Select(m => m.Groups[1].Value).ToHashSet();
        var font = Font("Rubik");
        var layout = Read(Format1);
        var used = new HashSet<string>();
        foreach (var layer in layout.Layers)
            foreach (var (name, value) in LayerUniforms.For(layer, layer.Kind == LayerKind.Text ? new TextTemplate(layer["text"], font) : null, 1, 1, false, false, 1, 4000))
            {
                Assert.Contains(name, known);
                Assert.True(float.IsFinite(value.X + value.Y + value.Z + value.W));
                used.Add(name);
            }
        Assert.Empty(known.Except(used).Except(["_MainTex_ST", "_Job", "_GameTime"]));
    }

    [Fact]
    public void WestMirrorsTheEast()
    {
        var layer = Read("<Machine><layers><picture><area>10 20 {progress}*0.3 5</area></picture></layers></Machine>").Layers[0];
        var values = LayerUniforms.For(layer, null, 1, 1, true, false, 1, 0).ToDictionary(v => v.Name, v => v.Value);
        Assert.Equal(90, values["_Area"].X);
        Assert.Equal(-30, values["_AreaLive"].X, 3);
        Assert.Equal(30, values["_AreaLive"].Z, 3);
    }
}
