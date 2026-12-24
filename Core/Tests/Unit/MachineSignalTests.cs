using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MachineSignalTests
{
    [Theory]
    [InlineData(true, true, false, false, 0, false, "None", "None")]
    [InlineData(true, true, true, false, 1, false, "None", "None")]
    [InlineData(true, true, true, false, 1, true, "None", "Output")]
    [InlineData(true, true, false, true, 1, true, "Ingredients", "Output")]
    [InlineData(true, true, false, true, 99, true, "Ingredients", "Output")]
    [InlineData(true, true, false, true, 100, true, "None", "Full")]
    [InlineData(true, true, false, false, 102, false, "None", "Full")]
    [InlineData(true, true, false, true, 0, true, "Ingredients", "None")]
    [InlineData(true, true, true, true, 0, false, "None", "None")]
    [InlineData(true, false, true, false, 1, false, "Fuel", "Output")]
    [InlineData(false, false, false, true, 0, false, "None", "None")]
    [InlineData(false, true, false, true, 1, false, "None", "Output")]
    public void Production(bool enabled, bool fueled, bool working, bool missing, int queued, bool refused,
        string input, string output)
    {
        var signal = MachineSignal.Production(enabled, fueled, working, missing, queued, 100, refused);
        Assert.Equal(input, signal.Input.ToString());
        Assert.Equal(output, signal.Output.ToString());
    }

    [Fact]
    public void NormalHandoffsAndIntentionalStopsAreQuiet()
    {
        Assert.False(MachineSignal.Jammed(89, false));
        Assert.True(MachineSignal.Jammed(90, false));
        Assert.False(MachineSignal.Jammed(600, true));
    }

    private static string Root => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(x => x.Key == "ModRoot").Value;

    [Fact]
    public void PulseIsSmoothSlowAndIndependentForEachBuilding()
    {
        Assert.Equal(.8f, SignalPanel.Brightness(SignalMode.Pulse, 0, 0), 5);
        Assert.Equal(.55f, SignalPanel.Brightness(SignalMode.Pulse, 750, 0), 5);
        Assert.Equal(.3f, SignalPanel.Brightness(SignalMode.Pulse, 1500, 0), 5);
        Assert.Equal(.55f, SignalPanel.Brightness(SignalMode.Pulse, 2250, 0), 5);
        Assert.Equal(.8f, SignalPanel.Brightness(SignalMode.Pulse, 3000, 0), 5);
        Assert.NotEqual(SignalPanel.Brightness(SignalMode.Pulse, 0, 1), SignalPanel.Brightness(SignalMode.Pulse, 0, 2));
        Assert.Equal(.8f, SignalPanel.Brightness(SignalMode.Steady, 900, 8));
        Assert.Equal(0f, SignalPanel.Brightness(SignalMode.Off, 900, 8));
        for (int tick = 0; tick < 3000; tick += 16)
            Assert.InRange(System.Math.Abs(SignalPanel.Brightness(SignalMode.Pulse, tick + 16, 913) -
                SignalPanel.Brightness(SignalMode.Pulse, tick, 913)), 0f, .009f);
    }

    [Theory]
    [InlineData("PRF_TypeOneAssembler_I", "Ingredients", "Steady")]
    [InlineData("PRF_TypeTwoAssembler_III", "Output", "Steady")]
    [InlineData("PRF_PartAssembler", "Full", "Pulse")]
    [InlineData("PRF_MeatGrinder", "Ingredients", "Off")]
    [InlineData("PRF_MeatGrinder", "Output", "Steady")]
    [InlineData("PRF_StoneWorks", "Ingredients", "Off")]
    [InlineData("PRF_StoneWorks", "Output", "Steady")]
    [InlineData("PRF_FurnaceI", "Fuel", "Steady")]
    [InlineData("PRF_AutoCrafter", "Bench", "Pulse")]
    [InlineData("PRF_SALAutoCooker", "Skill", "Pulse")]
    [InlineData("PRF_TheArtMachine", "Ingredients", "Off")]
    [InlineData("PRF_BillTypeMiner_I", "Full", "Pulse")]
    [InlineData("PRF_Slaughterhouse_II", "Output", "Steady")]
    [InlineData("PRF_MiniHelper", "Modules", "Pulse")]
    [InlineData("PRF_SimplePuller_II", "Output", "Off")]
    [InlineData("PRF_Conveyor_UG_I", "Output", "Off")]
    [InlineData("PRF_IOPort_II", "Link", "Pulse")]
    [InlineData("PRF_FuelingMachine", "Supply", "Steady")]
    public void ApprovedDefaults(string id, string issue, string mode)
        => Assert.Equal(mode, SignalPolicy.Resolve(SignalPolicy.For(id), System.Enum.Parse<MachineIssue>(issue), 0, 0).ToString());

    [Fact]
    public void GlobalAndBuildingModesInheritIndependentlyAndCanExplicitlyBeOff()
    {
        var group = SignalGroup.Assemblers;
        int global = SignalPolicy.WithOverride(0, MachineIssue.Ingredients, SignalMode.Pulse);
        int first = SignalPolicy.WithOverride(0, MachineIssue.Output, SignalMode.Off);
        first = SignalPolicy.WithOverride(first, MachineIssue.Ingredients, SignalMode.Steady);
        Assert.Equal(SignalMode.Steady, SignalPolicy.Resolve(group, MachineIssue.Ingredients, global, first));
        Assert.Equal(SignalMode.Pulse, SignalPolicy.Resolve(group, MachineIssue.Ingredients, global, 0));
        Assert.Equal(SignalMode.Off, SignalPolicy.Resolve(group, MachineIssue.Output, global, first));
        Assert.Equal(SignalMode.Steady, SignalPolicy.Resolve(group, MachineIssue.Output, global, 0));
        Assert.Equal(SignalMode.Pulse, SignalPolicy.Resolve(group, MachineIssue.Full, global, first));
        first = SignalPolicy.WithOverride(first, MachineIssue.Ingredients, SignalMode.Default);
        Assert.Equal(SignalMode.Pulse, SignalPolicy.Resolve(group, MachineIssue.Ingredients, global, first));
        Assert.Equal(SignalMode.Off, SignalPolicy.Resolve(group, MachineIssue.Output, global, first));
    }

    [Theory]
    [InlineData("PRF_ItemSlide")]
    [InlineData("PRF_SmartHopper")]
    public void StripTracksTheLipInAllFourGraphics(string id)
    {
        var panels = Enumerable.Range(0, 4).Select(r => SignalPanel.For(id, r)).ToArray();
        Assert.True(panels[0].Y < 0 && panels[2].Y > 0);
        Assert.True(panels[1].X < 0 && panels[3].X == -panels[1].X);
        Assert.True(panels[1].Width < panels[1].Height);
        Assert.All(panels, p =>
        {
            Assert.True(System.Math.Abs(p.X) + p.Width / 2 <= .5f);
            Assert.True(System.Math.Abs(p.Y) + p.Height / 2 <= .5f);
        });
    }

    [Fact]
    public void SignalMachinesEnableMapOverlaysIncludingInheritedAndConditionalDefs()
    {
        var buildings = Directory.GetFiles(Path.Combine(Root, "Defs/ThingDefs_Buildings"), "*.xml")
            .Concat(new[] { "Fishing/00_OnlyIfFish.xml", "Fridge/RimFridge.xml", "Fridge/SimpleFridge.xml",
                "Drones/RimAtomics.xml", "Drones/Vanilla_Fishing_Expanded.xml" }
                .Select(file => Path.Combine(Root, "Patches", file)))
            .SelectMany(path => XDocument.Load(path).Descendants("ThingDef")).ToList();
        var parents = buildings.Where(d => d.Attribute("Name") != null)
            .ToDictionary(d => (string)d.Attribute("Name"));
        string Inherited(XElement def, string field)
        {
            while (def != null)
            {
                if (def.Element(field) is { } found) return found.Value;
                parents.TryGetValue((string)def.Attribute("ParentName") ?? "", out def);
            }
            return null;
        }
        var native = new HashSet<string>();
        var configurable = new HashSet<string>();
        foreach (var def in buildings.Where(d => d.Element("defName") != null))
        {
            string id = def.Element("defName").Value;
            var panel = SignalPanel.For(id, 0);
            if (panel.Surface != SignalSurface.Callout)
            {
                native.Add(id);
                Assert.True(panel.Width > 0 && panel.Height > 0, id);
                Assert.Equal("true", Inherited(def, "drawGUIOverlay"));
            }
            int toggles = 0;
            for (var ancestor = def; ancestor != null;
                 ancestor = parents.GetValueOrDefault((string)ancestor.Attribute("ParentName") ?? ""))
            {
                toggles += ancestor.Element("comps")?.Elements("li")
                    .Count(c => c.Element("compClass")?.Value == "ProjectRimFactory.Common.CompSignalCallout") ?? 0;
                if (string.Equals((string)ancestor.Element("comps")?.Attribute("Inherit"), "false",
                        System.StringComparison.OrdinalIgnoreCase)) break;
            }
            var group = SignalPolicy.For(id);
            if (SignalPolicy.Rules(group).Length != 0)
            {
                Assert.Equal(1, toggles);
                configurable.Add(id);
            }
            string type = Inherited(def, "thingClass")?.Split('.').Last();
            if (type is "Building_SimpleAssembler" or "Building_Miner" or "Building_SmartAssembler"
                or "Building_Assembler_Learning" or "Building_AutoMachineTool" or "Building_ItemPuller"
                or "Building_HarvestPuller" or "Building_BeltConveyor" or "Building_BeltSplitter"
                or "Building_BeltConveyorUGConnector" or "Building_Shearer" or "Building_Milker"
                or "Building_GenericBodyResourceGatherer" or "Building_Slaughterhouse"
                or "Building_ArmoredSlaughterhouse" or "Building_Cultivator" or "Building_DeepQuarry"
                or "Building_DroneStationRefuelable" or "Building_FuelingMachine" or "Building_SmartHopper"
                or "Building_ItemSlide" or "Building_StorageUnitIOPort" or "Building_AdvancedStorageUnitIOPort"
                or "Building_IOPusher" or "Building_WorkTable")
            {
                Assert.True(Inherited(def, "drawGUIOverlay") == "true", id);
                if (!string.Equals((string)def.Attribute("Abstract"), "true", System.StringComparison.OrdinalIgnoreCase))
                    Assert.NotEmpty(SignalPolicy.Rules(group));
            }
        }
        Assert.Equal(43, native.Count);
        Assert.Contains("PRF_MiniHelper", configurable);
        Assert.Contains("PRF_MiniHelperAtomic", configurable);
        Assert.Contains("PRF_MiniHelperFishing", configurable);
        Assert.Contains("PRF_MiniDroneColumn", configurable);
        Assert.Contains("PRF_SimplePuller_I", configurable);
        Assert.Contains("PRF_TypeOneAssembler_I", configurable);
        Assert.Contains("PRF_AutoCrafterSimple", configurable);
        Assert.DoesNotContain("PRF_AutoCrafterSimple", native);
        Assert.Equal(SignalSurface.Callout, SignalPanel.For("PRF_Conveyor_Simple_I", 0).Surface);
    }

    [Theory]
    [InlineData("Russian")]
    [InlineData("English")]
    public void EverySymbolHasATooltip(string language)
    {
        var catalog = XDocument.Load(Path.Combine(Root, "Languages", language, "Keyed/Core.xml")).Root;
        foreach (var issue in System.Enum.GetValues<MachineIssue>().Where(i => i != MachineIssue.None))
            Assert.False(string.IsNullOrWhiteSpace(catalog.Element("RFE.Signal." + issue)?.Value));
        foreach (string key in new[] { "Need", "Queue" })
            Assert.Contains("{0}", catalog.Element("RFE.Signal." + key).Value);
        foreach (string key in new[] { "Callout", "CalloutDesc" })
            Assert.False(string.IsNullOrWhiteSpace(catalog.Element("RFE.Signal." + key)?.Value));
        foreach (var group in System.Enum.GetValues<SignalGroup>().Where(g => g != SignalGroup.None))
            Assert.False(string.IsNullOrWhiteSpace(catalog.Element("RFE.Signal.Group." + group)?.Value));
        foreach (var issue in System.Enum.GetValues<MachineIssue>().Where(i => i != MachineIssue.None))
            Assert.False(string.IsNullOrWhiteSpace(catalog.Element("RFE.Signal.Name." + issue)?.Value));
    }
}
