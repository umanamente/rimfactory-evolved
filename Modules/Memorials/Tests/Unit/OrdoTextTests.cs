using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class OrdoTextTests
{
    [Fact]
    public void TraditionalChineseOrdoTextKeepsBoldTitleAndRedBoldWarning()
    {
        var root = typeof(OrdoTextTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var catalog = XDocument.Load(Path.Combine(root, "Compatibility/Insanity/Languages/ChineseTraditional/Keyed/InsanityHelp.xml"));
        var text = catalog.Root.Elements("PaperclipFactory_OrdoText").Single().Value;

        Assert.Equal(0, CompositeFormat.Parse(text).MinimumArgumentCount);
        Assert.Equal(new[] { "<b>", "</b>", "<color=red>", "<b>", "</b>", "</color>" },
            Regex.Matches(text, "<[^>]+>").Select(tag => tag.Value));
    }
}
