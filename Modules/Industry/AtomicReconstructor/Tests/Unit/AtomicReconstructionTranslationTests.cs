using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class AtomicReconstructionTranslationTests
{
    [Theory]
    [InlineData(1, 1, "速度倍率：1（EMC 消耗系数：×1）")]
    [InlineData(2, 4, "速度倍率：2（EMC 消耗系数：×4）")]
    [InlineData(20, 400, "速度倍率：20（EMC 消耗系数：×400）")]
    public void SimplifiedChineseDisplaysTheAlreadyCalculatedConsumptionFactor(
        int speedFactor, int consumptionFactor, string expected)
    {
        var root = typeof(AtomicReconstructionTranslationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var catalog = XDocument.Load(Path.Combine(root, "Languages/ChineseSimplified/Keyed/Industry.AtomicReconstructor.xml"));
        var format = catalog.Root.Elements("AtomicReconstructionTab_Speed").Single().Value;

        Assert.Equal(expected, string.Format(CultureInfo.InvariantCulture, format, speedFactor, consumptionFactor));
    }
}
