using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class InsanityResearchTests
{
    [Fact]
    public void TraditionalChineseRiemannHypothesisPreservesOrdoRecordId()
    {
        var root = typeof(InsanityResearchTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var catalog = XDocument.Load(Path.Combine(root, "Compatibility/Insanity/Languages/ChineseTraditional",
            "DefInjected/ResearchProjectDef/PRF_Insanity.xml"));
        var description = catalog.Root.Elements("PRFRiemannHypothesis.description").Single().Value;
        var record = Assert.Single(Regex.Matches(description, @"\{[^{}]*\}"));

        Assert.Equal("{fb640e1a-1021-474b-b4ba-5ffe61bd2649}", record.Value);
    }
}
