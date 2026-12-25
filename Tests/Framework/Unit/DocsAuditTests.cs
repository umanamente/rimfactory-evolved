using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class DocsAuditTests : IDisposable
{
    private const string Article = DocsAudit.Folder + "/Storage/Crate.md";
    private readonly string root = Directory.CreateTempSubdirectory("rfe-docs-").FullName;

    public DocsAuditTests()
    {
        Write("Modules/Storage/Data/Defs/Crate.xml", """
            <Defs>
              <ThingDef Name="Base" Abstract="True">
                <designationCategory>Industrial</designationCategory>
                <size>(1,2)</size>
                <costList><Steel>5</Steel><WoodLog>10</WoodLog></costList>
                <comps><li><basePowerConsumption>50</basePowerConsumption></li></comps>
                <researchPrerequisites><li>Smithing</li></researchPrerequisites>
              </ThingDef>
              <ThingDef ParentName="Base">
                <defName>Crate</defName><label>crate</label>
                <costList><Steel>7</Steel></costList>
                <comps Inherit="False" />
                <researchPrerequisites><li>Crates</li></researchPrerequisites>
              </ThingDef>
              <ThingDef><defName>Hidden</defName></ThingDef>
            </Defs>
            """);
        Write("Docs/README.md", "[Devices](Gamers/Devices/README.md)");
        Write("Docs/Gamers/README.md", "[Index](../README.md)");
        Write(Article, """
            ---
            id: device/Crate
            defName: Crate
            category: Storage
            family: crate
            related: []
            requires: []
            scene: scene/crate
            language: en
            ---
            # Crate
            ## What it does
            ## How to build
            ## Operating states
            ## Common problems
            ## Related devices
            ## Technical details
            """);
        DocsAudit.Run(root, true);
    }

    public void Dispose() => Directory.Delete(root, true);

    [Fact]
    public void RepositoryDocumentationIsComplete()
    {
        var source = typeof(DocsAuditTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "SourceRoot").Value!;
        Assert.Empty(DocsAudit.Check(source, DeviceCatalog.Read(source)));
    }

    [Fact]
    public void CatalogFollowsXmlInheritance()
    {
        var device = Assert.Single(DeviceCatalog.Read(root));
        Assert.Equal("1×2", device.Size);
        Assert.Equal(7, device.Cost["Steel"]);
        Assert.Equal(10, device.Cost["WoodLog"]);
        Assert.Null(device.PowerUse);
        Assert.Equal(["Smithing", "Crates"], device.Research);
    }

    [Fact]
    public void EitherIntegrationCanProvideADevice()
    {
        foreach (var mod in new[] { "First", "Second" })
            Write($"Compatibility/Mods/{mod}/Data/Patches/Port.xml", $"""
                <Patch><Operation Class="PatchOperationFindMod"><mods><li>{mod} mod</li></mods><match><value>
                  <ThingDef><defName>Port</defName><designationCategory>Industrial</designationCategory></ThingDef>
                </value></match></Operation></Patch>
                """);
        Assert.Equal(["First mod", "Second mod"], DeviceCatalog.Read(root).Single(d => d.DefName == "Port").Requires);
    }

    [Theory]
    [InlineData("## Common problems", "## Problems", "missing section \"Common problems\"")]
    [InlineData("# Crate", "# Box", "the title must be \"crate\"")]
    [InlineData("related: []", "related: [Missing]", "unknown related device Missing")]
    [InlineData("requires: []", "requires: [Mod]", "requires must be []")]
    [InlineData("category: Storage", "category: Power", "does not match the directory")]
    [InlineData("family: crate\n", "", "missing field family")]
    [InlineData("## Technical details", "[Gone](Gone.md)\n## Technical details", "broken link Gone.md")]
    [InlineData("## Technical details", "[Gone](#gone)\n## Technical details", "broken link #gone")]
    public void InvalidArticleIsReported(string before, string after, string expected)
    {
        Assert.Empty(Errors());
        var text = File.ReadAllText(Path.Combine(root, Article)).ReplaceLineEndings("\n");
        Assert.Contains(before, text);
        Write(Article, text.Replace(before, after));
        Assert.Contains(Errors(), e => e.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void ChangedDefinitionMakesTheCatalogStale()
    {
        var path = "Modules/Storage/Data/Defs/Crate.xml";
        Write(path, File.ReadAllText(Path.Combine(root, path)).Replace("<Steel>7</Steel>", "<Steel>8</Steel>"));
        Assert.Contains($"{DocsAudit.Data}: out of date. Run --docs --write.", Errors());
        Assert.Contains($"{DocsAudit.Index}: out of date. Run --docs --write.", Errors());
    }

    [Fact]
    public void MissingAndUnreachablePagesAreReported()
    {
        File.Delete(Path.Combine(root, Article));
        Write("Docs/Orphan.md", "# Orphan");
        Write("Docs/ReleaseNotes/Orphan.md", "# Orphan");
        Write("Docs/ReleaseNotes/1.2.0/translations/german.md", "## Neues");
        Assert.Contains("Crate: no device article.", Errors());
        Assert.Equal(["Docs/Orphan.md", "Docs/ReleaseNotes/Orphan.md"], Errors().Where(e => e.Contains("not reachable")).Select(e => e.Split(':')[0]));
    }

    [Theory]
    [InlineData("# Belts\n\n<!-- summary: How belts pass through walls. -->\n\nText", 0)]
    [InlineData("# Belts\n\nText", 1)]
    [InlineData("# Belts\n\n<!-- summary: Short. -->\n\nText", 1)]
    [InlineData("# Belts\n\nText\n\n<!-- summary: How belts pass through walls. -->\n", 1)]
    public void DecisionNeedsASummaryBelowItsTitle(string text, int expected)
    {
        Write("Docs/maintainers/ADR/README.md", "# Index");
        Write("Docs/maintainers/ADR/belts.md", text);
        Assert.Equal(expected, Errors().Count(e => e.Contains("summary", StringComparison.Ordinal)));
    }

    private List<string> Errors() => DocsAudit.Check(root, DeviceCatalog.Read(root));

    private void Write(string path, string text)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
