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

    private static readonly Dictionary<string, string> Help = Files("/Localization/English/")
        .SelectMany(p => XDocument.Load(p).Root!.Elements()).Where(e => HelpOf(e) != null)
        .ToDictionary(e => HelpOf(e)!, e => e.Value);
    private static readonly Dictionary<string, XElement> Research = new[] { "Core", "Modules" }
        .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Root, p), "ResearchProjects_*.xml", SearchOption.AllDirectories))
        .SelectMany(p => XDocument.Load(p).Descendants("ResearchProjectDef")).Where(d => d.Element("defName") != null)
        .ToDictionary(d => d.Element("defName")!.Value);
    private static readonly string[] ResearchTexts = ["description", "discoveredLetterText"];

    private static string Fill(string def, string text) => new XmlDescriptionFields(Defs.GetValueOrDefault(def), Defs).Fill(text);

    private static string Description(string def) => Fill(def, Defs[def].Element("description")!.Value);

    private static string HelpOf(XElement entry) =>
        entry.Name.LocalName is var key && key.EndsWith("_HelpText") && Defs.ContainsKey(key[..^"_HelpText".Length])
            ? key[..^"_HelpText".Length] : null;

    private static IEnumerable<string> Files(string part) => new[] { "Core", "Modules", "Compatibility" }
        .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Root, p), "*.xml", SearchOption.AllDirectories))
        .Where(p => p.Replace('\\', '/').Contains(part));

    /// <summary>English texts that can hold names: descriptions, help of buildings and research.</summary>
    private static IEnumerable<(string Def, string Key, string Text)> EnglishTexts() =>
        Defs.Where(d => d.Value.Element("description") != null).Select(d => (d.Key, d.Key + ".description", d.Value.Element("description")!.Value))
            .Concat(Help.Select(h => (h.Key, h.Key + "_HelpText", h.Value)))
            .Concat(Research.SelectMany(d => ResearchTexts.Where(f => d.Value.Element(f) != null)
                .Select(f => (d.Key, d.Key + "." + f, d.Value.Element(f)!.Value))));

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

    [Theory]
    [InlineData("PRF_TheArtMaster", "skill level of 9, produces art at a skill level of 18 and does most other work at a skill level of 3")]
    [InlineData("PRF_SALAutoMinerI", "skill level of 12")]
    [InlineData("PRF_TypeOneAssembler_I", "Skill level: 10. Artistic: 9.")]
    [InlineData("PRF_DeepQuarry_mkII", "every 3 hours")]
    [InlineData("PRF_64k_Battery", "64 kW·d at 90%")]
    [InlineData("PRF_DigitalStorageUnit_I", "768 stacks")]
    public void EnglishHelpShowsTheValueOfTheField(string def, string expected) => Assert.Contains(expected, Fill(def, Help[def]));

    [Theory]
    [InlineData("PRF_BasicDrones", "10")]
    [InlineData("PRF_ImprovedDrones", "15")]
    [InlineData("PRF_AdvancedDrones", "20")]
    public void DroneResearchShowsTheSkillOfDrones(string def, string level)
    {
        Assert.All(ResearchTexts, f => Assert.Contains(level, Fill(def, Research[def].Element(f)!.Value)));
    }

    [Fact]
    public void ChangedFieldChangesTheText()
    {
        var def = new XElement(Defs["PRF_Sprinkler_I"]);
        def.Descendants("GrowRate").Single().Value = "7500";
        Assert.Equal("3 hours", new XmlDescriptionFields(def, Defs).Fill("{growth}"));
    }

    [Fact]
    public void EveryNameInEveryTextHasAValue()
    {
        var unresolved = EnglishTexts().Select(d => (d.Key, Text: Fill(d.Def, d.Text)))
            .Where(d => Braces.IsMatch(d.Text)).Select(d => d.Key + ": " + d.Text);
        Assert.Empty(unresolved);
    }

    [Fact]
    public void EveryNameIsUsed()
    {
        var used = EnglishTexts().SelectMany(d => Braces.Matches(d.Text)).Select(m => m.Value.Trim('{', '}'));
        Assert.Empty(DescriptionValues.Names.Except(used));
    }

    [Fact]
    public void TranslationsUseTheNamesOfTheEnglishText()
    {
        List<string> problems = [];
        var texts = EnglishTexts().Where(d => Braces.IsMatch(d.Text)).ToDictionary(d => d.Key);
        foreach (var file in Files("/Localization/"))
        {
            foreach (var entry in XDocument.Load(file).Root!.Elements())
            {
                if (!texts.TryGetValue(entry.Name.LocalName, out var english)) continue;
                if (!Names(english.Text).SequenceEqual(Names(entry.Value)))
                    problems.Add($"{file} {entry.Name}: {string.Join(" ", Names(entry.Value))} instead of {string.Join(" ", Names(english.Text))}");
                if (Braces.IsMatch(Fill(english.Def, entry.Value))) problems.Add($"{file} {entry.Name}: braces remain");
            }
        }
        Assert.Empty(problems);

        static IEnumerable<string> Names(string text) => Braces.Matches(text).Select(m => m.Value).Order(StringComparer.Ordinal);
    }
}
