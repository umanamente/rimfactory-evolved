using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class CommandTranslationTests
{
    public static IEnumerable<object[]> LocalizedCommands()
    {
        string[] languages =
        [
            "Russian", "ChineseSimplified", "ChineseTraditional", "Korean", "PortugueseBrazilian",
            "Ukrainian", "Italian", "Finnish", "French", "German", "Spanish", "SpanishLatin"
        ];
        string[] keys = ["RFE_Ports_Port", "RFE_Ports_Store", "RFE_Ports_Close",
            "RFE_Output_Button", "RFE_MachineSettings_Group"];

        foreach (var language in languages)
            foreach (var key in keys)
                yield return new object[] { language, key };
    }

    [Theory]
    [MemberData(nameof(LocalizedCommands))]
    public void CommandHasLocalizedLabel(string language, string key)
    {
        var english = Label("English", key);
        var localized = Label(language, key);

        Assert.False(string.IsNullOrWhiteSpace(localized));
        if (key == "RFE_Ports_Port" && (language is "French" or "German"))
            Assert.Equal("Port", localized);
        else
            Assert.NotEqual(english, localized);
    }

    private static string Label(string language, string key)
    {
        var root = typeof(CommandTranslationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var directory = Path.Combine(root, "Languages", language, "Keyed");
        var entries = Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories)
            .SelectMany(path => XDocument.Load(path).Root.Elements(key));

        return Assert.Single(entries).Value;
    }
}
