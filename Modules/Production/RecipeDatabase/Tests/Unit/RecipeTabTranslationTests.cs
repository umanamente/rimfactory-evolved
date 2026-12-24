using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class RecipeTabTranslationTests
{
    [Theory]
    [InlineData("English", "Forget")]
    [InlineData("Russian", "Забыть")]
    public void ForgetRecipeButtonHasOneLocalizedLabel(string language, string expected)
    {
        const string key = "PRF_RecipeTab_Button_Forget";
        var root = typeof(RecipeTabTranslationTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var directory = Path.Combine(root, "Languages", language, "Keyed");
        var entries = Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories)
            .SelectMany(path => XDocument.Load(path).Root.Elements(key));

        Assert.Equal(expected, Assert.Single(entries).Value);
    }
}
