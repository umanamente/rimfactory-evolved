using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class LocalizationCompletenessTests
{
    private static readonly string Root = typeof(LocalizationCompletenessTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;
    private static readonly string[] NewLanguages =
        ["Ukrainian", "Italian", "Finnish", "French", "German", "Spanish", "SpanishLatin"];

    private static readonly string[] Languages =
        ["Russian", "ChineseSimplified", "ChineseTraditional", "Korean", "PortugueseBrazilian", .. NewLanguages];

    public static IEnumerable<object[]> Locales() =>
        Languages.Select(language => new object[] { language });

    public static IEnumerable<object[]> ExpandedLocales() =>
        NewLanguages.Select(language => new object[] { language });

    private static Dictionary<string, string> Read(string directory, bool injected = false)
    {
        Assert.True(Directory.Exists(directory), directory);
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories))
        {
            var data = XDocument.Load(path);
            Assert.Equal("LanguageData", data.Root!.Name.LocalName);
            var relative = Path.GetRelativePath(directory, path);
            var type = relative.Split(Path.DirectorySeparatorChar)[0];
            if (type.EndsWith("Defs", StringComparison.Ordinal))
                type = type[..^1];

            foreach (var element in data.Root.Elements())
            {
                var key = (injected ? type + "/" : "") + element.Name.LocalName;
                Assert.True(result.TryAdd(key, element.Value), $"{path}: duplicate {key}");
                Assert.False(string.IsNullOrWhiteSpace(element.Value), $"{path}: empty {key}");
                Assert.True(CatalogAudit.Balanced(element.Value) && !element.Value.Contains('\uFFFD'),
                    $"{path}: invalid formatting in {key}");
            }
        }
        return result;
    }

    private static void AssertLiteralNumbers(string key, string source, string translated)
    {
        static string[] Numbers(string text)
        {
            string stripped = Regex.Replace(text, @"\{[^{}\r\n]+\}|<[/!a-zA-Z][^>\r\n]*>|\\[nrt]", "");
            return Regex.Matches(stripped, @"[0-9]+(?:[.,][0-9]+)?")
                .Select(match => match.Value.Replace(',', '.'))
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        Assert.True(Numbers(source).SequenceEqual(Numbers(translated)),
            $"{key}: numerical literals differ between {source} and {translated}");
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void EveryEnglishKeyExistsInEachSupportedLanguage(string language)
    {
        string[] scopes = ["", "Conflict", "Compatibility/Insanity"];
        foreach (var scope in scopes)
        {
            string folder = Path.Combine(Root, scope, "Languages");
            var english = Read(Path.Combine(folder, "English", "Keyed"));
            var translated = Read(Path.Combine(folder, language, "Keyed"));
            Assert.Empty(english.Keys.Except(translated.Keys));
            foreach (var (key, source) in english)
            {
                Assert.Equal(CatalogAudit.Parameters(source), CatalogAudit.Parameters(translated[key]));
                if (NewLanguages.Contains(language))
                    AssertLiteralNumbers(key, source, translated[key]);
            }

            // Shared symbols, format-only strings and a few cognates are intentional.
            // Other English text left verbatim requires review.
            string[] neutral =
            [
                "RFE_WagonShare", "RFE_WagonSeconds", "PRF.AutoMachineTool.SupplyPower.PercentLabel", "PRF.AutoMachineTool.SupplyPower.wdLabel",
                "PRF.AutoMachineTool.SupplyPower.BreakDownLine_Append", "PRF.AutoMachineTool.SupplyPower.BreakDownLine_End",
                "PRF.ThornyAuthor", "ProjectRimFactoryModName", "PRFViewOrdo", "PRF_UTD_ModExtension_Skills_Base",
                "PRF_UTD_DefModExtension_DroneStation_UnlimitedRange",
                "PRF_UTD_ModExtension_LearningAssembler_PositiveInfinity", "RFE_MachineSettings_GroupName", "RFE_Output_Quoted"
            ];
            string[] portuguese =
            [
                "PRF.AutoMachineTool.SupplyPower.TabName", "PRF_Settings_C_Patches_Header",
                "PRF.AutoMachineTool.Conveyor.DirectionPriority.Normal", "PRFDroneName", "PRF_Magenta",
                "PRF_ModifyProduct_Percent", "RFE.Quantum.Item", "RFE.Quantum.Total", "RFE.Slaughter.Total", "RFE_DisplayCoral",
                "RFE_DisplayPixels", "RFE_DroneControl_Title", "RFE_OutputNormal", "RFE_Stock_Material",
                "RFE_Stock_Total", "RFE_WagonDrones", "RFE_WagonMaterial", "RFE_WagonSumAll",
                "RFE.Looks.Original", "RFE.Looks.Group.Drones"
            ];
            string[] localizedCognates = language switch
            {
                "PortugueseBrazilian" => portuguese,
                "Italian" =>
                [
                    "RFE_WagonFuelName", "PRFDroneName", "PRF_Magenta", "RFE_Group_No", "RFE_WagonMax", "RFE_WagonMin",
                    "PRF.AutoMachineTool.SupplyPower.TabName", "RFE_Ports_High", "RFE_Ports_Low",
                    "RFE_WagonModuleController"
                ],
                "Finnish" =>
                [
                    "PRF_Magenta", "RFE_Ports_Low", "RFE_WagonMin"
                ],
                "French" =>
                [
                    "RFE_WagonFuelName", "PRFDroneName", "PRF_Cyan", "PRF_DescriptionPeriodMinutes", "PRF_Magenta", "RFE.Collection.Tab", "RFE.Quantum.Total", "RFE.Slaughter.Blast", "RFE.Slaughter.Total",
                    "RFE_DisplayCassette", "RFE_DisplayPixels", "RFE_DroneControl_Title",
                    "RFE_Group_Style", "RFE_Output_Machine", "RFE_Output_Where",
                    "RFE_Ports_Count", "RFE_Ports_High", "RFE_Ports_Low", "RFE_Ports_Port",
                    "RFE_Ports_Ports", "RFE_RotorIce", "RFE_Stock_Kinds", "RFE_Stock_Total",
                    "RFE_WagonDrones", "RFE_WagonGrade3", "RFE_WagonMax", "RFE_WagonMin", "SmartHopper_MaximumKeyword",
                    "SmartHopper_MinimumKeyword", "RFE.Looks.Group.Production", "RFE.Looks.Group.Agriculture", "RFE.Looks.Group.Drones", "RFE.Looks.Machines"
                ],
                "German" =>
                [
                    "PRF.AutoMachineTool.Conveyor.DirectionPriority.Normal",
                    "PRF.AutoMachineTool.Conveyor.OutputItemFilter.TabName", "PRF_Cyan", "PRF_Magenta",
                    "RFE.Memorial.Pegasus.Title", "RFE.Slaughter.Blast", "RFE_DisplayBrick",
                    "RFE_DisplayPink", "RFE_Group_Name", "RFE_Ports_Count", "RFE_Ports_High",
                    "RFE_Ports_Low", "RFE_Ports_Port", "RFE_Ports_Ports", "RFE_SplitterRoute_Title",
                    "RFE_Stock_Material", "RFE_WagonMaterial", "RFE_WagonMax", "RFE_WagonMin",
                    "RFE_WagonRadius", "RFE_WagonReserve", "RFE_Route_Title", "RFE_OutputNormal",
                    "PRF_Settings_C_Patches_Header", "SmartHopper_MaximumKeyword",
                    "SmartHopper_MinimumKeyword", "RFE.Looks.Original"
                ],
                "Spanish" or "SpanishLatin" =>
                [
                    "PRF.AutoMachineTool.Conveyor.DirectionPriority.Normal", "PRF_ChangeColorGizmo",
                    "PRF_Magenta", "RFE.Quantum.Total", "RFE.Slaughter.Total", "RFE_DisplayCoral", "RFE_DroneControl_Title",
                    "RFE_Group_No", "RFE_Stock_Material", "RFE_Stock_Total", "RFE_WagonDrones", "RFE_WagonMaterial", "RFE_WagonSumAll",
                    "PRF.AutoMachineTool.SupplyPower.TabName", "RFE_OutputNormal", "RFE.Looks.Original", "RFE.Looks.Group.Drones"
                ],
                _ => []
            };
            var acceptable = neutral.Concat(localizedCognates);
            Assert.Empty(english.Where(pair => pair.Value == translated[pair.Key])
                .Select(pair => pair.Key).Except(acceptable));
        }
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void EveryDirectPlayerFacingDefFieldHasATranslation(string language)
    {
        string[] fields = ["label", "description", "jobString", "reportString", "labelShort", "discoveredLetterTitle", "discoveredLetterText", "labelPlural"];
        var localized = Read(Path.Combine(Root, "Languages", language, "DefInjected"), true);
        var expected = Directory.EnumerateFiles(Path.Combine(Root, "Defs"), "*.xml", SearchOption.AllDirectories)
            .SelectMany(path => XDocument.Load(path).Root!.Elements())
            .Where(def => !string.Equals((string)def.Attribute("Abstract"), "true", StringComparison.OrdinalIgnoreCase) &&
                def.Element("defName") != null)
            .SelectMany(def => def.Elements().Where(field => fields.Contains(field.Name.LocalName) &&
                !string.IsNullOrWhiteSpace(field.Value))
                .Select(field => (Key: $"{def.Name.LocalName}/{def.Element("defName")!.Value}.{field.Name.LocalName}", field.Value)))
            .ToArray();

        Assert.NotEmpty(expected);
        Assert.Empty(expected.Select(field => field.Key).Except(localized.Keys));
        foreach (var field in expected)
        {
            Assert.Equal(CatalogAudit.Parameters(field.Value), CatalogAudit.Parameters(localized[field.Key]));
            if (NewLanguages.Contains(language))
                AssertLiteralNumbers(field.Key, field.Value, localized[field.Key]);
        }
    }

    [Fact]
    public void EnglishKeyedEntriesHaveTranslatorContext()
    {
        string[] scopes = ["", "Conflict", "Compatibility/Insanity"];
        foreach (string scope in scopes)
        {
            string directory = Path.Combine(Root, scope, "Languages", "English", "Keyed");
            foreach (string file in Directory.EnumerateFiles(directory, "*.xml"))
            {
                foreach (XElement element in XDocument.Load(file).Root!.Elements())
                {
                    var comment = Assert.IsType<XComment>(element.PreviousNode);
                    Assert.Contains("Translators:", comment.Value);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void ConditionalCatalogsCoverTheSameFieldsForExistingLanguages(string language)
    {
        var loadFolders = XDocument.Load(Path.Combine(Root, "LoadFolders.xml"));
        var scopes = loadFolders.Root!.Element("v1.7")!.Elements()
            .Select(element => element.Value)
            .Where(folder => folder.StartsWith("Compatibility/", StringComparison.Ordinal));

        // Historical Chinese entries refer to absent optional stuff adjectives
        // in the pinned Insanity add-on. Leave them available for older versions.
        string[] historicalAdjectives =
        [
            "ThingDef/PRFXComposite.stuffProps.stuffAdjective",
            "ThingDef/PRFYComposite.stuffProps.stuffAdjective",
            "ThingDef/PRFZComposite.stuffProps.stuffAdjective"
        ];
        foreach (var scope in scopes)
        {
            string folder = Path.Combine(Root, scope, "Languages");
            var localized = Read(Path.Combine(folder, language, "DefInjected"), true);
            var expected = Languages.SelectMany(locale =>
                Read(Path.Combine(folder, locale, "DefInjected"), true).Keys).Distinct();
            if (scope == "Compatibility/Insanity")
                expected = expected.Except(historicalAdjectives);
            Assert.Empty(expected.Except(localized.Keys));
        }
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void InsanityArchiveIdentifiersAndFermiFormattingArePreserved(string language)
    {
        var research = Read(Path.Combine(Root, "Compatibility", "Insanity", "Languages", language, "DefInjected"), true);
        Assert.Contains("{fb640e1a-1021-474b-b4ba-5ffe61bd2649}", research["ResearchProjectDef/PRFRiemannHypothesis.description"]);
        Assert.Contains("{490c3481-b420-4cf9-aa6d-88bcfe651cb0}", research["ResearchProjectDef/PRFPVersusNP.description"]);
        string fermi = research["ResearchProjectDef/PRFFermiParadox.description"];
        Assert.Contains("{43039413-a9ad-436d-99e1-63ec2cd944e5}", fermi);
        Assert.Contains("<i>", fermi);
        Assert.Contains("</i>", fermi);
    }

    [Fact]
    public void ElectricMotorHistoryUsesTheVerifiedDatesInEveryLanguage()
    {
        var english = XDocument.Load(Path.Combine(Root, "Defs/ResearchProjectDefs/ResearchProjects_Common.xml"))
            .Root!.Elements().Single(def => (string)def.Element("defName") == "PRF_CoreTierII")
            .Element("discoveredLetterText")!.Value;
        var texts = Languages.Select(language => Read(Path.Combine(Root, "Languages", language, "DefInjected"), true)
            ["ResearchProjectDef/PRF_CoreTierII.discoveredLetterText"]).Append(english);
        foreach (var text in texts)
        {
            Assert.Contains("1837", text);
            Assert.Contains("1838", text);
            Assert.DoesNotContain("1845", text);
        }
    }

    [Fact]
    public void ImportantTranslatorContextIsStoredAsXmlComments()
    {
        var memorial = XDocument.Load(Path.Combine(Root, "Languages/English/Keyed/Memorials.xml"));
        var description = memorial.Root!.Element("RFE.Memorial.Printer.Description")!;
        var note = Assert.IsType<XComment>(description.PreviousNode);
        Assert.Contains("gray goo", note.Value, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("doubl", note.Value, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("gray goo", description.Value);
        Assert.Contains("twice as much", description.Value);

        var wagons = XDocument.Load(Path.Combine(Root, "Languages/English/Keyed/Logistics.Wagons.xml"));
        var cargo = wagons.Root!.Element("RFE_WagonLoad")!;
        var cargoNote = Assert.IsType<XComment>(cargo.PreviousNode);
        Assert.Contains("{0}", cargoNote.Value);
        Assert.Contains("{1}", cargoNote.Value);

        var research = XDocument.Load(Path.Combine(Root, "Defs/ResearchProjectDefs/ResearchProjects_Common.xml"));
        var letter = research.Root!.Elements().Single(def => (string)def.Element("defName") == "PRF_CoreTierO")
            .Element("discoveredLetterText")!;
        Assert.Contains("Rest in Peace", Assert.IsType<XComment>(letter.PreviousNode).Value);
    }

    [Theory]
    [InlineData("Ukrainian", "сірого пилу", "вдвічі")]
    [InlineData("Italian", "polvere grigia", "doppio")]
    [InlineData("Finnish", "harmaata pölyä", "kaksinkertainen")]
    [InlineData("French", "poussière grise", "deux fois")]
    [InlineData("German", "grauer Staub", "doppelt")]
    [InlineData("Spanish", "polvo gris", "doble")]
    [InlineData("SpanishLatin", "polvo gris", "doble")]
    public void MemorialTranslationPreservesTheHiddenClues(string language, string dust, string doubling)
    {
        var text = Read(Path.Combine(Root, "Languages", language, "Keyed"))["RFE.Memorial.Printer.Description"];
        Assert.Contains(dust, text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(doubling, text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Thornsworth", text);
        Assert.Contains("\\n\\n", text);
        Assert.DoesNotContain("grey goo", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void WagonDroneJobReportPreservesTheTargetToken(string language)
    {
        var localized = Read(Path.Combine(Root, "Languages", language, "DefInjected"), true);
        Assert.Contains("TargetA", localized["JobDef/RFE_WagonDroneDeliver.reportString"]);
    }

    [Theory]
    [MemberData(nameof(ExpandedLocales))]
    public void ComputroniumPowerOfTenIsUnambiguous(string language)
    {
        var descriptions = Read(Path.Combine(Root, "Compatibility/Insanity", "Languages", language, "DefInjected"), true);
        Assert.Contains("10^63", descriptions["ThingDef/PRFComputronium.description"]);
    }

    [Fact]
    public void TheConditionalEmcHelpDoesNotDuplicateMainKeys()
    {
        var main = Read(Path.Combine(Root, "Languages", "English", "Keyed"));
        var conditional = Read(Path.Combine(Root, "Compatibility", "Insanity", "Languages", "English", "Keyed"));
        Assert.Contains("PaperclipFactory_OrdoText", conditional.Keys);
        Assert.Contains("PRF_EmcPowerGenerator_HelpText", conditional.Keys);
        foreach (var language in Languages)
            Assert.Empty(Read(Path.Combine(Root, "Languages", language, "Keyed")).Keys.Intersect(conditional.Keys));
        Assert.Empty(main.Keys.Intersect(conditional.Keys));
    }
}
