using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Industry.Machines;
using Xunit;

namespace ProjectRimFactory.Tests;

public class IndustryDisplayTests
{
    [Theory]
    [InlineData(1, "01234")]
    [InlineData(3, "024")]
    [InlineData(5, "04")]
    [InlineData(6, "04")]
    [InlineData(12, "04")]
    public void CuttingAlwaysEndsInFourBlocks(float rate, string expected)
    {
        var stroke = new MasonStroke();
        var stages = new List<int>();
        for (int i = 0; i <= 1000; i++)
        {
            float p = i / 1000f;
            stroke.Update(p, rate);
            int stage = stroke.Stage(p);
            if (stages.Count == 0 || stages[^1] != stage) stages.Add(stage);
        }
        Assert.Equal(expected, string.Concat(stages));
    }

    [Fact]
    public void ChangingSpeedCannotReassembleTheStone()
    {
        float[] rates = [1, 3, 6, 3, 1, 6, 1];
        for (int step = 1; step <= 20; step++)
        {
            var stroke = new MasonStroke();
            int last = 0;
            for (int i = 0; i <= 200; i++)
            {
                float progress = i / 200f;
                stroke.Update(progress, rates[i / step % rates.Length]);
                int stage = stroke.Stage(progress);
                Assert.InRange(stage, last, 4);
                last = stage;
            }
            Assert.Equal(4, last);
        }
    }

    [Fact]
    public void SpeedChangeDuringImpactKeepsTheScoredCut()
    {
        var stroke = new MasonStroke();
        stroke.Update(.09f, 1);
        stroke.Update(.10f, 6);
        Assert.Equal(1, stroke.Stage(.10f));
        stroke.Update(.25f, 6);
        Assert.Equal(1, stroke.From);
        Assert.Equal(4, stroke.Target);
        Assert.Equal(4, stroke.Stage(.70f));
    }

    [Fact]
    public void SculptureSizeUsesBothPlacementAndArtBounds()
    {
        float small = MachineMotion.PrintScale(1, 1);
        float large = MachineMotion.PrintScale(1, 3);
        float grand = MachineMotion.PrintScale(2, 3);
        Assert.Equal(.55f, small);
        Assert.True(small < large && large < grand);
        Assert.Equal(1f, MachineMotion.PrintScale(12, 12));
        Assert.Equal(small, MachineMotion.PrintScale(0, 0));
    }

    [Fact]
    public void RepeatOrdersCanChooseEveryVariantAtAFixedJobInterval()
    {
        var choices = Enumerable.Range(0, 200).Select(i => MachineMotion.Variant(i * 600, 8)).ToArray();
        Assert.Equal(8, choices.Distinct().Count());
        Assert.Equal(choices[5], MachineMotion.Variant(3000, 8));
        Assert.Equal(0, MachineMotion.Variant(int.MinValue, 1));
    }

    [Fact]
    public void RotorSpeedRemainsReadableOnFastForward()
    {
        Assert.True(MachineMotion.TurnsPerSecond(1) < MachineMotion.TurnsPerSecond(3));
        Assert.True(MachineMotion.TurnsPerSecond(3) < MachineMotion.TurnsPerSecond(5));
        Assert.Equal(MachineMotion.TurnsPerSecond(6), MachineMotion.TurnsPerSecond(12));
        Assert.InRange(MachineMotion.TurnsPerSecond(12), 0, .6f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, .25f)]
    [InlineData(3, .375f)]
    [InlineData(5, .5f)]
    [InlineData(6, .5f)]
    [InlineData(12, .5f)]
    public void PressAndGearKeepTheirPhaseAcrossSpeedChangesAndPauses(float speed, float cyclesPerSecond)
    {
        float phase = .875f;
        Assert.Equal(phase, MachineMotion.AdvanceCycle(phase, 0, speed));
        for (int i = 0; i < 16; i++)
        {
            phase = MachineMotion.AdvanceCycle(phase, 1f / 16, speed);
            Assert.InRange((int)(phase * 96), 0, 95);
        }
        Assert.Equal((.875f + cyclesPerSecond) % 1, phase);
    }

    [Fact]
    public void GearChangesSpeedWithoutJumpingOrReversing()
    {
        float phase = .96875f;
        foreach (float rate in new[] { 1f, 3f, 0f, 5f, 12f, 1f })
        {
            float next = MachineMotion.AdvanceCycle(phase, 1f / 16, rate);
            float degrees = (next - phase + 1) % 1 * 90;
            Assert.Equal(rate switch { 0 => 0f, 1 => 1.40625f, 3 => 2.109375f, _ => 2.8125f }, degrees);
            phase = next;
        }
    }

    [Fact]
    public void IndustryMenuAndAnimationsReferenceExistingAssets()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Industry.xml")).Root;
        var group = defs.Elements("DesignatorDropdownGroupDef").Single(g => (string)g.Element("defName") == "PRF_IndustryGroup");
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        var machines = defs.Elements("ThingDef").Where(x => (string)x.Element("designatorDropdown") == "PRF_IndustryGroup").ToArray();
        Assert.Equal(5, machines.Length);
        void Exists(string path) => Assert.True(File.Exists(Path.Combine(root, "Textures", path + ".png")), path);
        foreach (var (id, model) in new[] { ("PRF_StoneWorks", "Mason"), ("PRF_Recycler", "Recycler"),
                     ("PRF_MrTsArtMachine", "Printer"), ("PRF_MetalRefinery", "Refinery"), ("PRF_PartAssembler", "Parts") })
        {
            var def = machines.Single(x => (string)x.Element("defName") == id);
            var comp = def.Element("comps").Elements("li").Single(c =>
                (string)c.Attribute("Class") == "ProjectRimFactory.Industry.Machines.CompProperties_IndustrialDisplay");
            Assert.Equal(model, (string)comp.Element("model"));
            bool large = model is "Refinery" or "Parts";
            Assert.Equal(large ? "(3,3)" : "(2,2)", (string)def.Element("size"));
            if (large)
                Assert.Equal("(3.1,3.1)", (string)def.Element("graphicData").Element("drawSize"));
            Assert.Equal($"Industry/Machines/{model}Icon", (string)def.Element("uiIconPath"));
            Exists(def.Element("uiIconPath").Value);
            Exists(def.Element("graphicData").Element("texPath").Value);
        }
        foreach (string sprite in new[] { "whole", "first", "core", "halfL", "nw", "chipL", "chipR", "cap", "sole",
                     "Blade", "Blocks", "Press", "Rotors", "Sparks", "Recycle", "Head", "HeadOff", "HeadSoft", "Glow",
                     "Haze", "Rail", "RailSoft", "Glass", "Unknown", "RefineryCycle", "PartsGear" })
            Exists("Industry/Machines/" + sprite);
        var shader = XDocument.Load(Path.Combine(root, "Defs/ShaderDefs/Industry.xml"));
        Assert.True(File.Exists(Path.Combine(root, "Shaders/Map", shader.Descendants("fragmentShaderFileName").Single().Value)));
    }
}
