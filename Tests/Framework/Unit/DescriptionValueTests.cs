using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProjectRimFactory.Common;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

/// <summary>Descriptions take their numbers from the same fields as the machines.</summary>
public class DescriptionValueTests
{
    private static readonly string Root = typeof(DescriptionValueTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "SourceRoot").Value!;
    private static readonly Regex Braces = new(@"\{[^{}]*\}");

    private static readonly Dictionary<string, XElement> Defs = DeviceCatalog.ByName(DeviceCatalog.Defs(Root));

    private static string Description(string def) => new XmlDescriptionFields(Defs[def], Defs).Fill(Defs[def].Element("description")!.Value);

    [Theory]
    [InlineData("PRF_Sprinkler_I", "48 minutes")]
    [InlineData("PRF_Sprinkler_II", "1 hour ")]
    [InlineData("PRF_DeepQuarry_mkI", "every 8 hours")]
    [InlineData("PRF_DigitalStorageUnit_I", "768 stacks and uses 10 W")]
    [InlineData("PRF_SelfCookerII", "Cooking skill: 12. Work speed: ×1.5.")]
    [InlineData("PRF_MiniDroneColumn", "2 handy drones")]
    [InlineData("PRF_Conveyor_Simple_III", "3 times the standard speed (or 1.5x its predecessor)")]
    [InlineData("PRF_64k_Battery", "90% of the energy")]
    [InlineData("Building_RTCircuitBreaker_300k", "300000 Wd")]
    public void EnglishTextShowsTheValueOfTheField(string def, string expected) => Assert.Contains(expected, Description(def));

    [Fact]
    public void ChangedFieldChangesTheText()
    {
        var def = new XElement(Defs["PRF_Sprinkler_I"]);
        def.Descendants("GrowRate").Single().Value = "7500";
        Assert.Equal("3 hours", new XmlDescriptionFields(def, Defs).Fill("{growth}"));
    }

    [Fact]
    public void EveryNameInEveryDescriptionHasAValue()
    {
        var unresolved = Defs.Where(d => d.Value.Element("description") != null)
            .Select(d => (d.Key, Text: Description(d.Key))).Where(d => Braces.IsMatch(d.Text)).Select(d => d.Key + ": " + d.Text);
        Assert.Empty(unresolved);
    }

    [Fact]
    public void EveryNameIsUsed()
    {
        var used = Defs.Values.SelectMany(d => Braces.Matches(d.Element("description")?.Value ?? "")).Select(m => m.Value.Trim('{', '}'));
        Assert.Empty(DescriptionValues.Names.Except(used));
    }

    [Fact]
    public void TranslationsUseTheNamesOfTheEnglishText()
    {
        List<string> problems = [];
        foreach (var file in new[] { "Core", "Modules", "Compatibility" }
                     .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Root, p), "*.xml", SearchOption.AllDirectories))
                     .Where(p => p.Replace('\\', '/').Contains("/Localization/")))
        {
            foreach (var entry in XDocument.Load(file).Root!.Elements().Where(e => e.Name.LocalName.EndsWith(".description")))
            {
                if (!Defs.TryGetValue(entry.Name.LocalName[..^".description".Length], out var def) ||
                    def.Element("description")?.Value is not { } english || !Braces.IsMatch(english)) continue;
                if (!Names(english).SequenceEqual(Names(entry.Value)))
                    problems.Add($"{file} {entry.Name}: {string.Join(" ", Names(entry.Value))} instead of {string.Join(" ", Names(english))}");
                if (Braces.IsMatch(new XmlDescriptionFields(def, Defs).Fill(entry.Value))) problems.Add($"{file} {entry.Name}: braces remain");
            }
        }
        Assert.Empty(problems);

        static IEnumerable<string> Names(string text) => Braces.Matches(text).Select(m => m.Value).Order(StringComparer.Ordinal);
    }
}
