using System.Collections.Generic;
using System.Xml;
using ProjectRimFactory.Common;
using Xunit;
using static ProjectRimFactory.Common.RevivedCompatibility;
using static RimFactoryEvolved.CoreProvider;

namespace ProjectRimFactory.Tests;

public class RevivedCompatibilityTests
{
    private const string Addon = "example.addon";
    private const string Other = "example.other";

    [Theory]
    [InlineData(Revived, true)]
    [InlineData("  SPDSKATR.ProjectRimFactory  ", true)]
    [InlineData("spdskatr.projectrimfactory.drones", false)]
    [InlineData("com.spdskatr.projectrimfactory", false)]
    [InlineData(Lite, false)]
    [InlineData(Evolved, false)]
    public void OnlyMatchesTheExactDependency(string primary, bool expected)
    {
        Assert.Equal(expected, CanSupply(primary, null, id => id == Evolved));
    }

    [Fact]
    public void RecognizesAlternativeIdsAndRespectsOtherActiveProviders()
    {
        var alternatives = new List<string> { Revived, Evolved };
        Assert.True(CanSupply(Other, alternatives, id => id == Evolved));
        Assert.False(CanSupply(Other, alternatives, id => id == Other || id == Evolved));
        Assert.False(CanSupply(Revived, [Other, Evolved], id => id == Other || id == Evolved));
        Assert.False(CanSupply(Revived, null, id => id == Revived));
        Assert.Equal(new[] { Revived, Evolved }, alternatives);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AddsOnlyOneOrderRuleAndRejectsTheReverse(bool before)
    {
        var order = new AddonLoadOrder([Evolved, Addon]);
        Assert.True(order.TryOrder(Addon, before, out var first));
        Assert.True(first);
        Assert.True(order.TryOrder(Addon, before, out var repeat));
        Assert.False(repeat);
        Assert.False(order.TryOrder(Addon, !before, out var conflicting));
        Assert.False(conflicting);
    }

    [Fact]
    public void AnIndirectCycleBlocksTheRuleOnlyWhileTheIntermediateModIsActive()
    {
        foreach (var enabled in new[] { true, false })
        {
            var order = new AddonLoadOrder(enabled ? [Evolved, Addon, Other] : [Evolved, Addon]);
            order.Add(Addon, Other.ToUpperInvariant());
            order.Add(Other, Evolved);
            Assert.Equal(!enabled, order.TryOrder(Addon, false, out var needsRule));
            Assert.Equal(!enabled, needsRule);
        }
    }

    [Fact]
    public void AccountsForPreviouslyInferredRulesWhenCheckingCycles()
    {
        var order = new AddonLoadOrder([Evolved, Addon, Other]);
        order.Add(Addon, Other);
        Assert.True(order.TryOrder(Addon, false, out _));
        Assert.False(order.TryOrder(Other, true, out _));
    }

    private static XmlDocument Read(string body)
    {
        var doc = new XmlDocument();
        doc.LoadXml("<Defs>" + body + "</Defs>");
        return doc;
    }

    [Theory]
    [InlineData("MayRequire")]
    [InlineData("MayRequireAnyOf")]
    public void SubstitutesOnlyWholeIdsAndPreservesOtherConditions(string attribute)
    {
        var doc = Read($"<ThingDef {attribute}='other.id, SPDSKATR.ProjectRimFactory, {Revived}.extra' />");
        AdaptRequirements([doc]);
        var result = doc.OuterXml;
        Assert.Equal($"other.id,{Evolved}, {Revived}.extra", doc.DocumentElement["ThingDef"].GetAttribute(attribute));
        AdaptRequirements([doc]);
        Assert.Equal(result, doc.OuterXml);
    }

    [Fact]
    public void NeverEnablesBothBranchesEvenWhenTheyAreInDifferentFiles()
    {
        var legacy = Read($"<ThingDef MayRequire='{Revived}'><defName>Example</defName></ThingDef>");
        var modern = Read($"<ThingDef MayRequireAnyOf='{Other},{Evolved}'><defName>Example</defName></ThingDef>");
        var original = legacy.OuterXml;
        AdaptRequirements([legacy, modern]);
        Assert.Equal(original, legacy.OuterXml);
        AdaptRequirements([modern, legacy]);
        Assert.Equal(original, legacy.OuterXml);
    }

    [Fact]
    public void LeavesNestedRequirementsAndPatchesAlone()
    {
        var nested = Read($"<ThingDef><li MayRequire='{Revived}' /></ThingDef>");
        var patch = new XmlDocument();
        patch.LoadXml($"<Patch><Operation MayRequire='{Revived}' /></Patch>");
        var original = nested.OuterXml + patch.OuterXml;
        AdaptRequirements([nested, patch]);
        Assert.Equal(original, nested.OuterXml + patch.OuterXml);
    }
}
