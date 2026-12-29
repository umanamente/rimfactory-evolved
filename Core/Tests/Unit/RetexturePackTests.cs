using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProjectRimFactory.Skins;
using Xunit;

namespace ProjectRimFactory.Tests;

public class RetexturePackTests
{
    // The rule of the game for a package ID.
    private static readonly Regex PackageId = new(@"(?=.{1,60}$)^(?!\.)(?=.*?[.])(?!.*([.])\1+)[a-zA-Z0-9.]{1,}[a-zA-Z0-9]{1}$");

    [Theory]
    [InlineData("Copper Works", "CopperWorks")]
    [InlineData("Ünïcode 2!", "Unicode2")]
    public void FolderNameKeepsTheLetters(string name, string expected) => Assert.Equal(expected, PackMaker.Slug(name));

    [Theory]
    [InlineData("Copper Works", "Someone")]
    [InlineData("Медный завод", "Автор")]
    [InlineData("!!!", "...")]
    [InlineData("A very long name of a pack that does not fit anywhere at all", "An author with an equally long name for this test")]
    public void PackageIdIsAlwaysValid(string name, string author) => Assert.Matches(PackageId, PackMaker.PackageId(name, author));

    [Fact]
    public void NamesInOtherScriptsStayApart() => Assert.NotEqual(PackMaker.Slug("Медь"), PackMaker.Slug("Лёд"));

    [Fact]
    public void NewPackHasNoOriginalPictures()
    {
        string root = Directory.CreateTempSubdirectory("rfe-pack").FullName;
        try
        {
            string source = Path.Combine(root, "source.png"), pack = Path.Combine(root, "pack"), samples = Path.Combine(root, "samples");
            File.WriteAllText(source, "picture");
            PackMaker.Machine[] machines = [new("Prime", new Dictionary<string, string> { ["PrimeIcon.png"] = source })];
            PackMaker.Create(pack, samples, "Ice & <Snow>", "A", "1.7", machines);
            Assert.Equal(["About.xml", "Pack.xml"],
                Directory.GetFiles(pack, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order());
            Assert.True(Directory.Exists(Path.Combine(pack, "Skin", "Machines", "Prime")));
            Assert.True(File.Exists(Path.Combine(samples, "Prime", "PrimeIcon.png")));
            Assert.Equal("Ice & <Snow>", XDocument.Load(Path.Combine(pack, "About", "About.xml")).Root.Element("name").Value);
            Assert.Throws<IOException>(() => PackMaker.Create(pack, samples, "Ice", "A", "1.7", machines));
            Assert.True(File.Exists(Path.Combine(pack, "Defs", "Pack.xml")));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void WrongEntriesDoNotHideTheOthers()
    {
        const string good = """{"name":"<b>Ice</b>","author":"A","machines":3,"packageId":"a.b","steam":"12","picture":"ice.png"}""";
        string[] bad =
        [
            """{"name":"No link","machines":3,"picture":"a.png"}""",
            """{"name":"Script","machines":3,"picture":"a.png","page":"javascript:alert(1)"}""",
            """{"name":"Path","machines":3,"picture":"../a.png","steam":"12"}""",
            """{"name":"Number","machines":"three","picture":"a.png","steam":"12"}""",
            """{"name":"Steam","machines":3,"picture":"a.png","steam":"twelve"}"""
        ];
        var packs = PackCatalog.Parse($$"""{"format":1,"packs":[{{string.Join(",", bad.Append(good))}}]}""");
        Assert.Equal("bIce/b", Assert.Single(packs).Name);
        Assert.Throws<NotSupportedException>(() => PackCatalog.Parse("""{"format":2,"packs":[]}"""));
    }

    [Fact]
    public void PublishedCatalogIsValid()
    {
        string folder = Path.Combine(TestPaths.SourceRoot, "RetexturePacks"), json = File.ReadAllText(Path.Combine(folder, "catalog.json"));
        var packs = PackCatalog.Parse(json);
        Assert.Equal(JsonDocument.Parse(json).RootElement.GetProperty("packs").GetArrayLength(), packs.Count);
        Assert.All(packs, p =>
        {
            Assert.Matches(PackageId, p.PackageId);
            Assert.InRange(new FileInfo(Path.Combine(folder, p.Picture)).Length, 1, 300 * 1024);
        });
    }
}
