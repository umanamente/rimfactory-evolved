using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using ProjectRimFactory.Industry.Drills;
using Xunit;

namespace ProjectRimFactory.Tests;

public class DrillTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    // Decode the command sent to the ground light using the indicator shader's integer tick samples.
    private static int LampStep(DrillSignal signal, int tick, DrillModel model)
    {
        uint command = signal.LampCommand(model);
        int window = (int)(command >> 16);
        int age = Math.Clamp(tick - signal.Edge, 0, window);
        uint history = (1u << (window - age)) - 1;
        return BitOperations.PopCount(command & history) + ((command & 0x4000u) != 0 ? age : 0);
    }

    [Theory]
    [InlineData(DrillModel.AugerMkI, 7)]
    [InlineData(DrillModel.PulseMkI, 7)]
    [InlineData(DrillModel.PulseMkII, 10)]
    [InlineData(DrillModel.Plasma, 14)]
    public void CellLightFollowsIndicatorIncludingInterruptedFades(DrillModel model, int window)
    {
        Assert.Equal(window, DrillSignal.LampTicks(model));
        string file = model == DrillModel.AugerMkI
            ? "Map/RFE_DrillAugerMkILights.vert.glsl" : $"RFE_Drill{model}.glsl";
        Assert.Contains($"lampLevel({window})", File.ReadAllText(Path.Combine(Root, "Shaders", file)));

        DrillSignal signal = default;
        bool[] powered = new bool[600];
        for (int tick = 0; tick < powered.Length; tick++)
        {
            bool on = tick < 20 || tick is >= 23 and < 28 || tick is >= 30 and < 52 ||
                (tick >= 60 && tick < 570 && (tick % 5 < 2 || tick % 7 == 0));
            powered[tick] = on;
            signal.Set(on, tick);
            int expected = 0;
            for (int i = Math.Max(0, tick - window); i < tick; i++)
                if (powered[i]) expected++;
            int step = LampStep(signal, tick, model);
            Assert.Equal(expected, step);
            uint command = signal.LampCommand(model);
            Assert.Equal((uint)window, command >> 16);
            Assert.Equal(on, (command & 0x4000u) != 0);

            double x = (double)expected / window;
            float level = (float)step / window;
            Assert.Equal(x * x * (3 - 2 * x), level * level * (3f - 2f * level), 5);
        }
    }

    [Fact]
    public void GroundLightBufferIsDeclaredForBothTheVertexShaderAndMaterialLoader()
    {
        const string name = "RFE_DrillGroundLight";
        var shaders = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/Drills.xml")).Root;
        var program = shaders.Elements("ShaderDef").Single(x => (string)x.Element("defName") == name)
            .Element("shaderProgram");
        var type = shaders.Elements("ShaderTypeDef").Single(x => (string)x.Element("defName") == name);
        Assert.Equal("Map/" + name, (string)type.Element("shaderPath"));
        foreach (string stage in new[] { "vertexShaderFileName", "fragmentShaderFileName" })
        {
            string source = File.ReadAllText(Path.Combine(Root, "Shaders/Map", program.Element(stage).Value));
            Assert.Contains("readonly buffer _DrillLightData", source);
            Assert.Contains("float _GameTime;", source);
        }
    }

    [Fact]
    public void CellLightUsesTheCurrentTickEvenWhenIntermediateFramesAreSkipped()
    {
        DrillSignal signal = default;
        signal.Set(true, 101);
        signal.Set(false, 105);
        signal.Set(true, 108);
        Assert.Equal(4, LampStep(signal, 108, DrillModel.AugerMkI));
        Assert.Equal(4, LampStep(signal, 112, DrillModel.AugerMkI));
        Assert.Equal(7, LampStep(signal, 115, DrillModel.AugerMkI));
        signal.Set(false, 119);
        signal.Set(true, 119);
        Assert.Equal(7, LampStep(signal, 125, DrillModel.AugerMkI));
        signal.Set(false, 126);
        Assert.Equal(0, LampStep(signal, 200, DrillModel.AugerMkI));
    }

    [Fact]
    public void RestartDuringLiftRetainsDepthHistory()
    {
        DrillSignal signal = default;
        Assert.True(signal.Set(true, 200));
        Assert.False(signal.Set(true, 250));
        Assert.True(signal.Set(false, 420));
        Assert.True(signal.Set(true, 447));
        Assert.Equal(200, signal.Epoch);
        var data = new DrillInstance(Vector4.One, 1, in signal);
        Assert.Equal(0x80000000u | 447, data.Command);
        Assert.Equal(0xf8000000u, data.Recent);
        Assert.Equal(uint.MaxValue, data.Oldest);
        Assert.True(signal.Set(false, 447));
        Assert.True(signal.Set(true, 627));
        Assert.Equal(627, signal.Epoch);
        Assert.Equal(0u, signal.History[4]);
        Assert.Equal(0u, signal.History[0]);
    }

    [Fact]
    public void FixedSizeHistoryMatchesLast160TicksAcrossWordBoundaries()
    {
        Assert.Equal(20, Marshal.SizeOf<DrillHistory>());
        Assert.Equal(48, Marshal.SizeOf<DrillInstance>());
        DrillSignal signal = default;
        bool[] ticks = new bool[20000];
        int tick = 0;
        bool on = false;
        int[] gaps = [1, 1, 31, 32, 33, 63, 64, 95, 127, 128, 159, 160, 179, 180, 181];
        for (int i = 0; i < 10000; i++)
        {
            int end = tick + (i < gaps.Length ? gaps[i] : 1);
            Array.Fill(ticks, on, tick, end - tick);
            tick = end;
            on = !on;
            Assert.True(signal.Set(on, tick));
            var data = new DrillInstance(Vector4.One, 0, in signal);
            uint[] words = [data.Recent, data.Prior, data.Older, data.Earlier, data.Oldest];
            for (int j = 0; j < 160; j++)
                Assert.Equal(tick > j && ticks[tick - 1 - j], (words[j / 32] & (1u << (j % 32))) != 0);
        }
    }

    [Theory]
    [InlineData("PRF_DeepQuarry_mkI", "AugerMkI", "(2,2)")]
    [InlineData("PRF_DeepQuarry_mkII", "PulseMkI", "(2,2)")]
    [InlineData("PRF_DeepQuarry_mkIII", "PulseMkII", "(3,3)")]
    [InlineData("PRF_BillTypeMiner_I", "Plasma", "(3,3)")]
    public void ExistingDrillUsesCompleteModel(string id, string model, string size)
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Miners.xml")).Root;
        var def = defs.Elements("ThingDef").Single(x => (string)x.Element("defName") == id);
        var group = defs.Elements("DesignatorDropdownGroupDef")
            .Single(x => (string)x.Element("defName") == "PRF_MinersGroup");
        Assert.Equal("Placed", group.Element("iconSource").Value);
        Assert.Equal(size, def.Element("size").Value);
        Assert.Equal(model, def.Element("comps").Elements().Single(x =>
            (string)x.Attribute("Class") == "ProjectRimFactory.Industry.Drills.CompProperties_DrillDisplay")
            .Element("model").Value);
        void Texture(string path) => Assert.True(File.Exists(Path.Combine(Root, "Textures", path + ".png")), path);
        Texture(def.Element("graphicData").Element("texPath").Value);
        Assert.Equal($"Industry/Drills/{model}Preview", (string)def.Element("uiIconPath"));
        Texture(def.Element("uiIconPath").Value);
        Texture($"Industry/Drills/{model}Icon");
        Texture("Industry/Drills/" + model + "Lights");
        if (model.StartsWith("Pulse")) Texture("Industry/Drills/" + model + "Tool");
        var shaders = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/Drills.xml")).Root;
        foreach (string pass in new[] { "Tool", "Chips", "Lights" })
        {
            string name = "RFE_Drill" + model + pass;
            var shader = shaders.Elements("ShaderDef").Single(x => x.Element("defName").Value == name);
            var type = shaders.Elements("ShaderTypeDef").Single(x => x.Element("defName").Value == name);
            Assert.Equal("Map/" + name, type.Element("shaderPath").Value);
            foreach (string stage in new[] { "vertexShaderFileName", "fragmentShaderFileName" })
                Assert.True(File.Exists(Path.Combine(Root, "Shaders/Map", shader.Element("shaderProgram").Element(stage).Value)));
        }
    }
}
