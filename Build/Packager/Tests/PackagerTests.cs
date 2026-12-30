using System;
using System.IO;
using System.Linq;
using Xunit;

namespace RimFactory.Build.Tests;

public sealed class PackagerTests
{
    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("rfe-package-").FullName;
        public string Add(string path, string value)
        {
            var destination = Path.Combine(Root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.WriteAllText(destination, value);
            return destination;
        }

        public void Module(string id, string body = "") =>
            Add($"Modules/{id.Replace('.', '/')}/Module.xml", $"<Module Schema=\"1\" Id=\"{id}\">{body}</Module>");

        public void Dispose() => Directory.Delete(Root, true);

        public void Package(ProjectLayout layout, string main, string conflict, string server = null)
        {
            // Minimal fixtures reserve the final load position for the conflict assembly.
            var path = Path.Combine(Root, "Build/Package/LoadFolders.template.xml");
            var template = System.Xml.Linq.XDocument.Load(path);
            var current = template.Root!.Element("v1.7")!;
            if (current.Elements().Count() == 1 && current.Elements().Single().Value == "/")
            {
                int last = Directory.GetFiles(Root, "Module.xml", SearchOption.AllDirectories)
                    .SelectMany(file => System.Xml.Linq.XDocument.Load(file).Root!.Elements("Load"))
                    .Select(row => (int)row.Attribute("Ordinal")!).DefaultIfEmpty(1).Max();
                current.Add(new System.Xml.Linq.XElement("li",
                    new System.Xml.Linq.XAttribute("Ordinal", Math.Max(1, last) + 1), "Conflict"));
                template.Save(path);
            }
            layout.Package(main, conflict, server);
        }

        public void PreparePackage()
        {
            Add("Build/Package/About/About.xml", "<ModMetaData/>");
            Add("Build/Package/About/Manifest.xml", "<Manifest/>");
            Add("Build/Package/About/TellTheModder.xml", "<TellTheModder><github>https://github.com/owner/mod</github></TellTheModder>");
            Add("Build/Package/LoadFolders.template.xml", "<loadFolders><v1.7><li>/</li></v1.7></loadFolders>");
            Add("Docs/maintainers/Localization/Translators.md", "Guide");
            Add("LICENSE", "License");
            Add("CREDITS.md", "Credits");
            Add("THIRD_PARTY_NOTICES.md", "Notices");
            Add("RetexturePacks/README.md", "For authors");
            Add("RetexturePacks/catalog.json", "{}");
            Add("RetexturePacks/copper.jpg", "picture");
        }
    }

    [Fact]
    public void AutomaticDiscoveryIncludesCodeAssetsAndEmbeddedModels()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("Logistics.Test", """
            <Map From="Graphics/Textures/" To="Textures/Transit/" />
            <Embed From="Graphics/Models/Model.mesh" LogicalName="RFE.Test.mesh" />
            """);
        var code = fixture.Add("Modules/Logistics/Test/Code/Test.cs", "class Test {}");
        fixture.Add("Modules/Logistics/Test/Graphics/Textures/Belt.png", "image");
        fixture.Add("Modules/Logistics/Test/Graphics/Models/Model.mesh", "mesh");
        fixture.Add("Modules/Logistics/Test/Graphics/Art/Sources/Belt.svg", "source");
        fixture.Add("Modules/Logistics/Test/Tests/Unit/Test.cs", "test");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        layout.ValidateCompilation(fixture.Add("compile.txt", code));
        var resources = fixture.Add("resources.txt", "");
        layout.WriteResources(resources);
        Assert.EndsWith("|RFE.Test.mesh", File.ReadAllLines(resources).Single());
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var package = Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved");
        Assert.Equal("image", File.ReadAllText(Path.Combine(package, "Textures/Transit/Belt.png")));
        Assert.False(Directory.Exists(Path.Combine(package, "Graphics")));
        Assert.False(Directory.Exists(Path.Combine(package, "Tests")));
        Assert.Equal(["catalog.json", "copper.jpg"], Directory.GetFiles(Path.Combine(package, "RetexturePacks")).Select(Path.GetFileName).Order());
    }

    [Theory]
    [InlineData("<Requires Module=\"Missing\" />")]
    [InlineData("<Requires Module=\"Test\" />")]
    [InlineData("<Map From=\"../escape\" To=\"Textures/image.png\" />")]
    [InlineData("<Unknown />")]
    [InlineData("<Map From=\"Graphics/Textures/missing.png\" To=\"Textures/image.png\" />")]
    public void InvalidModuleFailsDiscovery(string body)
    {
        using var fixture = new Fixture();
        fixture.Module("Test", body);
        Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover());
    }

    [Theory]
    [InlineData(64, true, true)]
    [InlineData(999_999, true, true)]
    [InlineData(1_000_000, true, false)]
    [InlineData(64, false, false)]
    public void PreviewIsOptionalAndMustBeASmallPng(int size, bool png, bool valid)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        string main = fixture.Add("main.dll", "main"), conflict = fixture.Add("conflict.dll", "conflict");
        var output = Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/About/Preview.png");
        ProjectLayout Discover()
        {
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            return layout;
        }
        fixture.Package(Discover(), main, conflict);
        Assert.False(File.Exists(output));

        var data = new byte[size];
        if (png) new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(data, 0);
        File.WriteAllBytes(fixture.Add("Build/Package/About/Preview.png", ""), data);
        if (valid)
        {
            fixture.Package(Discover(), main, conflict);
            Assert.Equal(data, File.ReadAllBytes(output));
        }
        else Assert.Throws<InvalidDataException>(() => fixture.Package(Discover(), main, conflict));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://reports.example.dev")]
    public void TheReportServerIsOnlyInThePackage(string server)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Package(new ProjectLayout(fixture.Root), fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"), server);
        var reports = System.Xml.Linq.XDocument.Load(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/About/TellTheModder.xml")).Root!;
        Assert.Equal(string.IsNullOrEmpty(server) ? null : server, reports.Element("server")?.Value);
        Assert.Equal("https://github.com/owner/mod", reports.Element("github")!.Value);
    }

    [Fact]
    public void DuplicateOutputReportsBothInputs()
    {
        using var fixture = new Fixture();
        fixture.Module("A");
        fixture.Module("B");
        fixture.Add("Modules/A/Graphics/Textures/Shared.png", "A");
        fixture.Add("Modules/B/Graphics/Textures/Shared.png", "B");
        var error = Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover());
        Assert.Contains("Shared.png", error.Message);
        Assert.Contains(Path.Combine("Modules", "A"), error.Message);
        Assert.Contains(Path.Combine("Modules", "B"), error.Message);
    }

    [Fact]
    public void RepackagingRemovesThePreviousModuleOutput()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        var output = Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/Defs/A.xml");
        Assert.True(File.Exists(output));
        Directory.Delete(Path.Combine(fixture.Root, "Modules/A"), true);
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        Assert.False(File.Exists(output));
    }

    public static System.Collections.Generic.IEnumerable<object[]> InvalidCases()
    {
        yield return new object[] { "art-doc", "Composition source", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Graphics/Art/Sources/input.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Graphics/Art/Sources/input.xml", "<Defs><FromArtwork/></Defs>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "bad-localization", "localization path", new string[] {
            "Modules/A/Localization/English/DefInjected/ThingDef/X.xml", "<LanguageData/>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "broken-xml", "Fail.xml", new string[] {
            "Modules/A/Data/Defs/Fail.xml", "<Defs><ThingDef>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "cycle", "Dependency cycle", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Requires Module=\"B\"/></Module>",
            "Modules/B/Module.xml", "<Module Schema=\"1\" Id=\"B\"><Requires Module=\"A\"/></Module>",
        } };
        yield return new object[] { "double-embed", "duplicate embedded resource", new string[] {
            "Modules/A/Graphics/Models/A.mesh", "test",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Embed From=\"Graphics/Models/A.mesh\" LogicalName=\"RFE.X.mesh\"/><Embed From=\"Graphics/Models/A.mesh\" LogicalName=\"RFE.X.mesh\"/></Module>",
        } };
        yield return new object[] { "dupe", "Duplicate LoadFolders", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Map From=\"Data/Defs/Test.xml\" To=\"Compatibility/X/Defs/Test.xml\"/><Load Version=\"v1.7\" Ordinal=\"2\" Folder=\"Compatibility/X\" IfModActive=\"test\" IfModNotActive=\"other\"/><Load Version=\"v1.7\" Ordinal=\"3\" Folder=\"Compatibility/X\" IfModNotActive=\"other\" IfModActive=\"test\"/></Module>",
            "Modules/A/Data/Defs/Test.xml", "<Defs/>",
        } };
        yield return new object[] { "dupe-across-documents", "composition nodes", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/><Part Package=\"Defs/MixedAgain.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Data/Defs/A.xml", "<Defs><ThingDef/></Defs>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "dupe-same", "Duplicate LoadFolders", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Map From=\"Data/Defs/Test.xml\" To=\"Compatibility/X/Defs/Test.xml\"/><Load Version=\"v1.7\" Ordinal=\"2\" Folder=\"Compatibility/X\" IfModActive=\"test\"/><Load Version=\"v1.7\" Ordinal=\"3\" Folder=\"Compatibility/X\" IfModActive=\"test\"/></Module>",
            "Modules/A/Data/Defs/Test.xml", "<Defs/>",
        } };
        yield return new object[] { "empty-seg", "Invalid module ID", new string[] {
            "Modules/A..B/Module.xml", "<Module Schema=\"1\" Id=\"A..B\"></Module>",
        } };
        yield return new object[] { "extra", "Missing or empty LoadFolders", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Load Version=\"v1.7\" Ordinal=\"2\" Folder=\"Compatibility/Missing\" IfModActive=\"example.sample\"/></Module>",
        } };
        yield return new object[] { "invalid-data", "no rule", new string[] {
            "Modules/A/Data/Defz/Lost.xml", "<Defs/>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "missingowner", "no module owner", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
            "Modules/B/Code/b.cs", "class B {}",
        } };
        yield return new object[] { "missingpart", "Composition source", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "nested", "Unexpected child", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Requires Module=\"B\"><Invalid/></Requires></Module>",
            "Modules/B/Module.xml", "<Module Schema=\"1\" Id=\"B\"/>",
        } };
        yield return new object[] { "nested-map", "Unexpected child", new string[] {
            "Modules/A/Data/Defs/A.xml", "<Defs/>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Map From=\"Data/Defs/A.xml\" To=\"Defs/A.xml\"><Invalid/></Map></Module>",
        } };
        yield return new object[] { "overlap", "composition nodes", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"2\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Data/Defs/A.xml", "<Defs><ThingDef/></Defs>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "same-key", "Duplicate localization key", new string[] {
            "Modules/A/Localization/English/Keyed.xml", "<LanguageData><PRF_a>b</PRF_a><PRF_a>b</PRF_a></LanguageData>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "unknown", "Unknown element", new string[] {
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"><Misspelled /></Module>",
        } };
        yield return new object[] { "unknowncomp", "unknown element", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Partt Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Data/Defs/A.xml", "<Defs><ThingDef/></Defs>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
        yield return new object[] { "unused", "Unassigned composition", new string[] {
            "Build/Package/Compositions.xml", "<Compositions><Part Package=\"Defs/Mixed.xml\" Source=\"Modules/A/Data/Defs/A.xml\" Order=\"1\" Start=\"1\" Count=\"1\"/></Compositions>",
            "Modules/A/Data/Defs/A.xml", "<Defs><ThingDef/><ThingDef/></Defs>",
            "Modules/A/Module.xml", "<Module Schema=\"1\" Id=\"A\"></Module>",
        } };
    }

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public void InvalidInputsFailForTheExpectedReason(string name, string diagnostic, string[] files)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        for (int i = 0; i < files.Length; i += 2) fixture.Add(files[i], files[i + 1]);
        var error = Assert.ThrowsAny<Exception>(() =>
        {
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        });
        Assert.Contains(diagnostic, error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved")), name);
    }

    [Fact]
    public void CompositionRetainsRootAttributesAndSurroundingComments()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", """<!--header--><Defs marker="value"><!--entry--><ThingDef/><!--tail--></Defs><!--footer-->""");
        fixture.Add("Build/Package/Compositions.xml", """<Compositions><Part Package="Defs/Mixed.xml" Source="Modules/A/Data/Defs/A.xml" Order="1" Start="1" Count="1"/></Compositions>""");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var xml = File.ReadAllText(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/Defs/Mixed.xml"));
        Assert.Contains("<!--header-->", xml);
        Assert.Contains("marker=\"value\"", xml);
        Assert.Contains("<!--entry-->", xml);
        Assert.Contains("<!--tail-->", xml);
        Assert.EndsWith("<!--footer-->", xml);
    }

    [Fact]
    public void InvalidXmlLeavesLastPublishedPackageAndManifestIntact()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        var parent = Path.Combine(fixture.Root, "artifacts/package");
        var manifest = File.ReadAllBytes(Path.Combine(parent, "manifest.json"));
        var package = Path.Combine(parent, "RimFactoryEvolved");
        var old = Directory.GetFiles(package, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllBytes);
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><ThingDef>");
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        Assert.Throws<InvalidDataException>(() => fixture.Package(layout, main, conflict));
        Assert.Equal(manifest, File.ReadAllBytes(Path.Combine(parent, "manifest.json")));
        Assert.Equal(old.Keys.Order(), Directory.GetFiles(package, "*", SearchOption.AllDirectories).Order());
        foreach (var file in old) Assert.Equal(file.Value, File.ReadAllBytes(file.Key));
    }

    [Fact]
    public void ModelSignatureChangesForNameBytesAndRemovalOnly()
    {
        using var fixture = new Fixture();
        var model = fixture.Add("Modules/A/Graphics/Models/A.mesh", "mesh");
        var list = fixture.Add("resources.txt", "");
        string Signature(string name)
        {
            fixture.Module("A", $"<Embed From=\"Graphics/Models/A.mesh\" LogicalName=\"{name}.mesh\"/>");
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            layout.WriteResources(list);
            return File.ReadAllText(list + ".signature");
        }
        var a = Signature("A");
        var timestamp = File.GetLastWriteTimeUtc(list + ".signature");
        Assert.Equal(a, Signature("A"));
        Assert.Equal(timestamp, File.GetLastWriteTimeUtc(list + ".signature"));
        var b = Signature("B");
        Assert.NotEqual(a, b);
        Assert.Equal(a, Signature("A"));
        var originalTime = File.GetLastWriteTimeUtc(model);
        File.WriteAllText(model, "new mesh");
        File.SetLastWriteTimeUtc(model, originalTime);
        Assert.NotEqual(a, Signature("A"));
        File.Delete(model);
        fixture.Module("A");
        var removed = new ProjectLayout(fixture.Root);
        removed.Discover();
        removed.WriteResources(list);
        Assert.Equal("[]", File.ReadAllText(list + ".signature"));
    }

    [Fact]
    public void LocalizationKeysMayRepeatInDifferentScopesAndTypes()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A", """<Load Version="v1.7" Ordinal="2" Folder="Compatibility/Test" IfModActive="test.mod"/>""");
        fixture.Add("Modules/A/Localization/English/Keyed.xml", "<LanguageData><Key>main</Key></LanguageData>");
        fixture.Add("Modules/A/Localization/English/ThingDef.xml", "<LanguageData><Key>def</Key></LanguageData>");
        fixture.Add("Modules/A/Localization/English/Test/Keyed/Addon.xml", "<LanguageData><Key>addon</Key></LanguageData>");
        fixture.Module("B");
        fixture.Add("Modules/B/Localization/Russian/Keyed.xml", "<LanguageData><Key>other language</Key></LanguageData>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        fixture.Add("Modules/B/Localization/English/Keyed.xml", "<LanguageData><Key>different owner</Key></LanguageData>");
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        Assert.Contains("Duplicate localization key", Assert.Throws<InvalidDataException>(() => fixture.Package(layout, main, conflict)).Message);
    }

    [Theory]
    [InlineData("<!DOCTYPE Defs [<!ENTITY x 'unsafe'>]><Defs>&x;</Defs>", "DTD")]
    [InlineData("<Patch/>", "expected Defs")]
    public void CopiedXmlMustMatchItsDestination(string content, string diagnostic)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", content);
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var error = Assert.Throws<InvalidDataException>(() =>
            fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict")));
        Assert.Contains(diagnostic, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LockedManifestRestoresPreviousPackageOnWindows()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><ThingDef/></Defs>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        var parent = Path.Combine(fixture.Root, "artifacts/package");
        var manifest = Path.Combine(parent, "manifest.json");
        var oldManifest = File.ReadAllBytes(manifest);
        var asset = Path.Combine(parent, "RimFactoryEvolved/Defs/A.xml");
        var oldAsset = File.ReadAllBytes(asset);
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Changed/></Defs>");
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        using (File.Open(manifest, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = Record.Exception(() => fixture.Package(layout, main, conflict));
            Assert.True(error is IOException or UnauthorizedAccessException, $"Expected manifest replacement failure, got {error}");
        }
        Assert.Equal(oldManifest, File.ReadAllBytes(manifest));
        Assert.Equal(oldAsset, File.ReadAllBytes(asset));
        Assert.Empty(Directory.GetDirectories(parent, ".stage-*"));
        Assert.Empty(Directory.GetDirectories(parent, ".previous-*"));
    }

    [Fact]
    public void MapDirectoryCasingMustBeConsistentAcrossOwners()
    {
        using var fixture = new Fixture();
        fixture.Module("A", """<Map From="Graphics/Textures/A.png" To="Textures/Shared/A.png"/>""");
        fixture.Module("B", """<Map From="Graphics/Textures/B.png" To="Textures/shared/B.png"/>""");
        fixture.Add("Modules/A/Graphics/Textures/A.png", "first");
        fixture.Add("Modules/B/Graphics/Textures/B.png", "second");
        var error = Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover());
        Assert.Contains("Directory case collision", error.Message);
        fixture.Module("B", """<Map From="Graphics/Textures/B.png" To="Textures/Shared/B.png"/>""");
        new ProjectLayout(fixture.Root).Discover();
    }

    [Fact]
    public void DisjointCompositionSlicesCanBelongToDifferentDocuments()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<!--header--><Defs><One/><!--middle--><Two/><Three/></Defs><!--footer-->");
        fixture.Add("Build/Package/Compositions.xml", """
            <Compositions>
              <Part Package="Defs/Outer.xml" Source="Modules/A/Data/Defs/A.xml" Order="1" Start="1" Count="1"/>
              <Part Package="Defs/Inner.xml" Source="Modules/A/Data/Defs/A.xml" Order="1" Start="2" Count="1"/>
              <Part Package="Defs/Outer.xml" Source="Modules/A/Data/Defs/A.xml" Order="2" Start="3" Count="1"/>
            </Compositions>
            """);
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var package = Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/Defs");
        var outer = File.ReadAllText(Path.Combine(package, "Outer.xml"));
        var inner = File.ReadAllText(Path.Combine(package, "Inner.xml"));
        Assert.Contains("<!--header-->", outer);
        Assert.Contains("<!--footer-->", outer);
        Assert.Contains("<One", outer);
        Assert.Contains("<Three", outer);
        Assert.DoesNotContain("<Two", outer);
        Assert.Contains("<!--middle-->", inner);
        Assert.Contains("<Two", inner);
        Assert.DoesNotContain("<!--header-->", inner);
        Assert.DoesNotContain("<!--footer-->", inner);
    }

    [Theory]
    [InlineData("Modules/A/Data/Defs/file.xml", false, false)]
    [InlineData("Modules/A/Data/Defs/file.xml", true, false)]
    [InlineData("Modules/A/Data/defs/File.xml", false, true)]
    [InlineData("Modules/a/Data/Defs/File.xml", true, true)]
    public void CompositionRequiresExactSourceSpelling(string alias, bool reverse, bool separate)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        const string actual = "Modules/A/Data/Defs/File.xml";
        fixture.Add(actual, "<Defs><One/></Defs>");
        string first = reverse ? alias : actual;
        string second = reverse ? actual : alias;
        string destination = separate ? "Defs/Other.xml" : "Defs/Mixed.xml";
        fixture.Add("Build/Package/Compositions.xml", $"""
            <Compositions>
              <Part Package="Defs/Mixed.xml" Source="{first}" Order="1" Start="1" Count="1"/>
              <Part Package="{destination}" Source="{second}" Order="{(separate ? 1 : 2)}" Start="1" Count="1"/>
            </Compositions>
            """);
        var error = Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover());
        Assert.Contains(alias, error.Message);
        Assert.Contains("Composition source", error.Message);
    }

    [Fact]
    public void CompositionAcceptsDistinctFilesWithTheSameName()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Module("B");
        fixture.Add("Modules/A/Data/Defs/File.xml", "<Defs><One/></Defs>");
        fixture.Add("Modules/B/Data/Defs/File.xml", "<Defs><Two/></Defs>");
        fixture.Add("Build/Package/Compositions.xml", """
            <Compositions>
              <Part Package="Defs/Mixed.xml" Source="Modules/A/Data/Defs/File.xml" Order="1" Start="1" Count="1"/>
              <Part Package="Defs/Mixed.xml" Source="Modules/B/Data/Defs/File.xml" Order="2" Start="1" Count="1"/>
            </Compositions>
            """);
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var result = System.Xml.Linq.XDocument.Load(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/Defs/Mixed.xml"));
        Assert.Equal(new[] { "One", "Two" }, result.Root!.Elements().Select(e => e.Name.LocalName));
    }

    [Theory]
    [InlineData("Compatibility", "Missing or empty")]
    [InlineData("Compatibility/X/Defs", "Missing or empty")]
    [InlineData("Compatibility/x", "Missing or empty")]
    [InlineData("Conflict", "no LoadFolders rule")]
    public void CurrentLoadMustAddressExactScope(string folder, string diagnostic)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Add("Build/Package/LoadFolders.template.xml", $"""
            <loadFolders><v1.7><li>/</li><li>Conflict</li>{(folder == "Conflict" ? "" : $"<li>{folder}</li>")}</v1.7></loadFolders>
            """);
        fixture.Module("A", """<Map From="Data/Defs/A.xml" To="Compatibility/X/Defs/A.xml"/>""");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var error = Assert.Throws<InvalidDataException>(() => layout.Package(fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict")));
        Assert.Contains(diagnostic, error.Message);
    }

    [Fact]
    public void LoadFoldersRejectVersionsTheModDoesNotSupport()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Add("Build/Package/LoadFolders.template.xml",
            "<loadFolders><v1.6><li>/</li></v1.6><v1.7><li>/</li><li>Conflict</li></v1.7></loadFolders>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var error = Assert.Throws<InvalidDataException>(() => layout.Package(fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict")));
        Assert.Contains("Unsupported LoadFolders version v1.6", error.Message);
    }

    [Fact]
    public void TemplateOnlyOrdinalsDeterminePublishedOrder()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Add("Build/Package/LoadFolders.template.xml",
            """<loadFolders><v1.7><li Ordinal="2">/</li><li Ordinal="1">Conflict</li></v1.7></loadFolders>""");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        layout.Package(fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var rows = System.Xml.Linq.XDocument.Load(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/LoadFolders.xml"))
            .Root!.Element("v1.7")!.Elements().ToArray();
        Assert.Equal(new[] { "Conflict", "/" }, rows.Select(row => row.Value));
        Assert.All(rows, row => Assert.Null(row.Attribute("Ordinal")));
    }

    [Theory]
    [InlineData("Graphics/Textures/X.xml", "Textures/X.png", "Invalid extension")]
    [InlineData("Data/Defs/X.txt", "Defs/X.xml", "Invalid extension")]
    [InlineData("Data/Settings/X.xml", "Settings/examples.txt", "invalid runtime mapping")]
    [InlineData("Data/Defs/X.xml", "Conflict/Defs/X.xml", "invalid runtime mapping")]
    [InlineData("Localization/English/Keyed.xml", "Languages/English/DefInjected/ThingDef/X.xml", "invalid runtime mapping")]
    [InlineData("Localization/English/ThingDef.xml", "Languages/Russian/DefInjected/ThingDef/X.xml", "invalid runtime mapping")]
    [InlineData("Localization/English/Keyed.xml", "Compatibility/X/Languages/English/Keyed/X.xml", "invalid runtime mapping")]
    public void MapPreservesInputKindAndLocalizationScope(string input, string target, string diagnostic)
    {
        using var fixture = new Fixture();
        fixture.Module("A", $"""<Map From="{input}" To="{target}"/>""");
        fixture.Add("Modules/A/" + input, "<Defs/>");
        Assert.Contains(diagnostic, Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
    }

    [Fact]
    public void CompositionCannotPublishIntoConflictOrConsumeAnExplicitMap()
    {
        using var fixture = new Fixture();
        fixture.Module("A", """<Map From="Data/Defs/A.xml" To="Defs/Renamed.xml"/>""");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        const string recipe = """<Compositions><Part Package="Defs/Mixed.xml" Source="Modules/A/Data/Defs/A.xml" Order="1" Start="1" Count="1"/></Compositions>""";
        fixture.Add("Build/Package/Compositions.xml", recipe);
        Assert.Contains("Map and composition", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
        fixture.Module("A");
        fixture.Add("Build/Package/Compositions.xml", recipe.Replace("Defs/Mixed.xml", "Conflict/Defs/Mixed.xml"));
        Assert.Contains("invalid composition destination", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
    }

    [Fact]
    public void DirectoryMapMayServeOtherFilesBesideComposition()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A", """<Map From="Data/Defs/" To="Defs/Mapped/"/>""");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        fixture.Add("Modules/A/Data/Defs/B.xml", "<Defs/>");
        fixture.Add("Build/Package/Compositions.xml", """<Compositions><Part Package="Defs/Mixed.xml" Source="Modules/A/Data/Defs/A.xml" Order="1" Start="1" Count="1"/></Compositions>""");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var dest = Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/Defs");
        Assert.True(File.Exists(Path.Combine(dest, "Mixed.xml")));
        Assert.True(File.Exists(Path.Combine(dest, "Mapped/B.xml")));
        Assert.False(File.Exists(Path.Combine(dest, "Mapped/A.xml")));
    }

    [Theory]
    [InlineData("BodyDefs", "BodyDef")]
    [InlineData("BodyPartDefs", "BodyPartDef")]
    [InlineData("DesignationCategoryDefs", "DesignationCategoryDef")]
    [InlineData("JobDefs", "JobDef")]
    [InlineData("PawnKindDefs", "PawnKindDef")]
    [InlineData("RecipeDefs", "RecipeDef")]
    [InlineData("ResearchProjectDefs", "ResearchProjectDef")]
    [InlineData("ResearchTabDefs", "ResearchTabDef")]
    [InlineData("ScenarioDefs", "ScenarioDef")]
    [InlineData("TerrainDefs", "TerrainDef")]
    [InlineData("ThingCategoryDefs", "ThingCategoryDef")]
    [InlineData("ThingDefs", "ThingDef")]
    [InlineData("TraderKindDefs", "TraderKindDef")]
    [InlineData("WorkGiverDefs", "WorkGiverDef")]
    public void HistoricalTypeAliasesCannotDuplicateKeys(string alias, string canonical)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Module("B");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        foreach (bool reverse in new[] { false, true })
        {
            string first = reverse ? canonical : alias;
            string second = reverse ? alias : canonical;
            var firstFile = fixture.Add($"Modules/A/Localization/English/{first}.xml", "<LanguageData><Key>one</Key></LanguageData>");
            var secondFile = fixture.Add($"Modules/B/Localization/English/{second}.xml", $"<LanguageData><Key>{(reverse ? "two" : "one")}</Key></LanguageData>");
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            var error = Assert.Throws<InvalidDataException>(() => fixture.Package(layout, main, conflict));
            Assert.Contains(Path.GetFullPath(firstFile), error.Message);
            Assert.Contains(Path.GetFullPath(secondFile), error.Message);
            File.Delete(firstFile);
            File.Delete(secondFile);
        }
    }

    [Fact]
    public void UnrecognizedPluralTypeIsIndependent()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Localization/English/ExampleCustomDef.xml", "<LanguageData><Key>one</Key></LanguageData>");
        fixture.Add("Modules/A/Localization/English/ExampleCustomDefs.xml", "<LanguageData><Key>two</Key></LanguageData>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
    }

    [Fact]
    public void ReadOnlyPreviousPackageIsCleanedAfterPublication()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        string parent = Path.Combine(fixture.Root, "artifacts/package");
        string asset = Path.Combine(parent, "RimFactoryEvolved/Defs/A.xml");
        File.SetAttributes(asset, File.GetAttributes(asset) | FileAttributes.ReadOnly);
        var neighbor = fixture.Add("artifacts/package/.previous-neighbor/keep.txt", "keep");
        try
        {
            fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Two/></Defs>");
            layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            fixture.Package(layout, main, conflict);
            Assert.Contains("<Two/>", File.ReadAllText(asset));
            Assert.Equal("keep", File.ReadAllText(neighbor));
            Assert.Single(Directory.GetDirectories(parent, ".previous-*"));
            Assert.Empty(Directory.GetDirectories(parent, ".stage-*"));
            AssertPublishedHash(parent, asset);
        }
        finally
        {
            if (File.Exists(asset)) File.SetAttributes(asset, FileAttributes.Normal);
        }
    }

    private static void AssertPublishedHash(string parent, string asset)
    {
        using var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(parent, "manifest.json")));
        var row = manifest.RootElement.EnumerateArray().Single(e => e.GetProperty("Path").GetString() == "Defs/A.xml");
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(asset))).ToLowerInvariant();
        Assert.Equal(hash, row.GetProperty("SHA256").GetString());
    }

    [Fact]
    public void CleanupFailureDoesNotInvalidateCommittedPair()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Two/></Defs>");
        string failedPath = null;
        layout = new ProjectLayout(fixture.Root)
        {
            DeletePrevious = path => { failedPath = path; throw new IOException("Simulated cleanup failure"); }
        };
        layout.Discover();
        fixture.Package(layout, main, conflict);
        string parent = Path.Combine(fixture.Root, "artifacts/package");
        string asset = Path.Combine(parent, "RimFactoryEvolved/Defs/A.xml");
        Assert.Contains("<Two/>", File.ReadAllText(asset));
        AssertPublishedHash(parent, asset);
        Assert.Equal(Path.GetFullPath(Assert.Single(Directory.GetDirectories(parent, ".previous-*"))), failedPath);
        Assert.Contains("<One/>", File.ReadAllText(Path.Combine(failedPath!, "Defs/A.xml")));
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        AssertPublishedHash(parent, asset);
        Assert.Single(Directory.GetDirectories(parent, ".previous-*"));
    }

    [Fact]
    public void PublicationLockProtectsPreviousResult()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        string parent = Path.Combine(fixture.Root, "artifacts/package");
        string asset = Path.Combine(parent, "RimFactoryEvolved/Defs/A.xml");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Two/></Defs>");
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        using (File.Open(Path.Combine(parent, ".package.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => fixture.Package(layout, main, conflict));
        Assert.Contains("<One/>", File.ReadAllText(asset));
        AssertPublishedHash(parent, asset);
        layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, main, conflict);
        Assert.Contains("<Two/>", File.ReadAllText(asset));
        AssertPublishedHash(parent, asset);
    }

    [Theory]
    [InlineData("obj")]
    [InlineData("bin")]
    [InlineData(".local")]
    [InlineData(".git")]
    [InlineData("artifacts")]
    [InlineData("__pycache__")]
    [InlineData("OBJ")]
    public void EmbeddedModelMustBeAnEnumeratedOwnedFile(string hidden)
    {
        using var fixture = new Fixture();
        string path = $"Graphics/Models/Parts/{hidden}/Model.mesh";
        fixture.Add("Modules/A/" + path, "mesh");
        fixture.Module("A", $"""<Embed From="{path}" LogicalName="Test.mesh"/>""");
        Assert.Contains("Missing owned embedded model", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
    }

    [Fact]
    public void EmbeddedModelSpellingMustMatchEverySegment()
    {
        using var fixture = new Fixture();
        fixture.Add("Modules/A/Graphics/Models/Parts/Model.mesh", "mesh");
        fixture.Module("A", """<Embed From="Graphics/Models/parts/Model.mesh" LogicalName="Test.mesh"/>""");
        Assert.Contains("casing", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
        fixture.Module("A", """<Embed From="Graphics/Models/Parts/Model.mesh" LogicalName="Test.mesh"/>""");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var list = fixture.Add("resources.txt", "");
        layout.WriteResources(list);
        Assert.EndsWith("|Test.mesh", File.ReadAllText(list));
    }

    [Fact]
    public void EmbeddedModelMustExistAndHaveUniqueIdentity()
    {
        using var fixture = new Fixture();
        fixture.Module("A", """<Embed From="Graphics/Models/A.mesh" LogicalName="Test.mesh"/>""");
        Assert.Contains("Missing owned embedded model", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
        fixture.Add("Modules/A/Graphics/Models/A.mesh", "first");
        fixture.Add("Modules/A/Graphics/Models/B.mesh", "second");
        fixture.Module("A", """<Embed From="Graphics/Models/A.mesh" LogicalName="Test.mesh"/><Embed From="Graphics/Models/B.mesh" LogicalName="Test.mesh"/>""");
        Assert.Contains("duplicate embedded resource", Assert.Throws<InvalidDataException>(() => new ProjectLayout(fixture.Root).Discover()).Message);
    }

    [Theory]
    [InlineData("IfModActive='X' IfModNotActive='x'")]
    [InlineData("IfModActiveAll='A,B' IfModNotActive='b'")]
    public void ContradictoryLoadConditionsCannotPublish(string attributes)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Add("Build/Package/LoadFolders.template.xml",
            $"<loadFolders><v1.7><li>/</li><li>Conflict</li><li {attributes}>Compatibility/X</li></v1.7></loadFolders>");
        fixture.Module("A", """<Map From="Data/Defs/A.xml" To="Compatibility/X/Defs/A.xml"/>""");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        Assert.Contains("Compatibility/X", Assert.Throws<InvalidDataException>(() =>
            fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"))).Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void MixedOrdinalsReserveExplicitPositions(int explicitPosition)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Add("Build/Package/LoadFolders.template.xml",
            $"<loadFolders><v1.7><li Ordinal='{explicitPosition}'>/</li><li>Conflict</li></v1.7></loadFolders>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict"));
        var rows = System.Xml.Linq.XDocument.Load(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved/LoadFolders.xml"))
            .Root!.Element("v1.7")!.Elements().ToArray();
        Assert.Equal("/", rows[explicitPosition - 1].Value);
        Assert.All(rows, row => Assert.Null(row.Attribute("Ordinal")));
    }

    [Fact]
    public void LoadConditionCanonicalizationMatchesAllSmallTruthTables()
    {
        string[] names = ["A", "B", "C"];
        string Ids(int mask) => string.Join(",", names.Where((_, i) => (mask & (1 << i)) != 0));
        var byTruth = new System.Collections.Generic.Dictionary<int, ProjectLayout.LoadConditionKey>();
        var byKey = new System.Collections.Generic.Dictionary<ProjectLayout.LoadConditionKey, int>();
        for (int any = 0; any < 8; any++)
        for (int all = 0; all < 8; all++)
        for (int not = 0; not < 8; not++)
        {
            var row = new System.Xml.Linq.XElement("li", "Compatibility/X");
            if (any != 0) row.SetAttributeValue("IfModActive", Ids(any));
            if (all != 0) row.SetAttributeValue("IfModActiveAll", Ids(all));
            if (not != 0) row.SetAttributeValue("IfModNotActive", Ids(not));
            int truth = 0;
            for (int active = 0; active < 8; active++)
                if ((any == 0 || (active & any) != 0) && (active & all) == all && (active & not) == 0)
                    truth |= 1 << active;
            if (truth == 0)
            {
                Assert.Throws<InvalidDataException>(() => ProjectLayout.LoadKey(row, "v1.7"));
                continue;
            }
            var key = ProjectLayout.LoadKey(row, "v1.7");
            if (byTruth.TryGetValue(truth, out var previous)) Assert.Equal(previous, key);
            else byTruth.Add(truth, key);
            if (byKey.TryGetValue(key, out int previousTruth)) Assert.Equal(previousTruth, truth);
            else byKey.Add(key, truth);
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string newFile, string existingFile, IntPtr reserved);

    [Fact]
    public void ReadOnlyHardLinkRemainsUnchangedAcrossPublications()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        string main = fixture.Add("main.dll", "main");
        string conflict = fixture.Add("conflict.dll", "conflict");
        void Publish()
        {
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            fixture.Package(layout, main, conflict);
        }
        Publish();
        string parent = Path.Combine(fixture.Root, "artifacts/package");
        string asset = Path.Combine(parent, "RimFactoryEvolved/Defs/A.xml");
        string sibling = Path.Combine(fixture.Root, "sibling.xml");
        Assert.True(CreateHardLink(sibling, asset, IntPtr.Zero),
            new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error()).Message);
        File.SetAttributes(sibling, File.GetAttributes(sibling) | FileAttributes.ReadOnly);
        var original = File.GetAttributes(sibling);
        try
        {
            foreach (string value in new[] { "Two", "Three" })
            {
                fixture.Add("Modules/A/Data/Defs/A.xml", $"<Defs><{value}/></Defs>");
                Publish();
                Assert.Contains($"<{value}/>", File.ReadAllText(asset));
                AssertPublishedHash(parent, asset);
                Assert.Equal("<Defs><One/></Defs>", File.ReadAllText(sibling));
                Assert.Equal(original, File.GetAttributes(sibling));
                Assert.Empty(Directory.GetDirectories(parent, ".stage-*"));
            }
        }
        finally
        {
            File.SetAttributes(sibling, FileAttributes.Normal);
        }
    }

    [Theory]
    [InlineData("Keyed.xml", "<LanguageData xmlns:y='urn:demo'><y:Probe>value</y:Probe></LanguageData>", false)]
    [InlineData("ThingDefs.xml", "<LanguageData><Probe xmlns='urn:demo'>value</Probe></LanguageData>", true)]
    [InlineData("ThingDefs.xml", "<LanguageData xmlns:y='urn:demo'><Probe>value</Probe></LanguageData>", false)]
    public void LocalizationNamespacePolicy(string file, string content, bool duplicate)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Localization/English/" + file, content);
        if (duplicate)
            fixture.Add("Modules/A/Localization/English/ThingDef.xml", "<LanguageData><Probe>other</Probe></LanguageData>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var main = fixture.Add("main.dll", "main");
        var conflict = fixture.Add("conflict.dll", "conflict");
        if (content.Contains("<y:") || content.Contains("Probe xmlns"))
        {
            string message = Assert.Throws<InvalidDataException>(() => fixture.Package(layout, main, conflict)).Message;
            Assert.Contains("namespace", message);
            Assert.Contains("urn:demo", message);
            Assert.Contains(file, message);
            Assert.False(Directory.Exists(Path.Combine(fixture.Root, "artifacts/package/RimFactoryEvolved")));
        }
        else fixture.Package(layout, main, conflict);
    }

    [Theory]
    [InlineData("", "Defs/A.xml")]
    [InlineData("<Map From='Data/Defs/A.xml' To='Defs/Mapped.xml'/>", "Defs/Mapped.xml")]
    [InlineData("<Map From='Data/Defs/' To='Defs/Other/'/>", "Defs/Other/A.xml")]
    public void MalformedRuntimeXmlReportsSourceAndDestination(string map, string destination)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A", map);
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        string main = fixture.Add("main.dll", "main");
        string conflict = fixture.Add("conflict.dll", "conflict");
        void Publish()
        {
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            fixture.Package(layout, main, conflict);
        }
        Publish();
        string parent = Path.Combine(fixture.Root, "artifacts/package");
        string published = Path.Combine(parent, "RimFactoryEvolved", destination);
        byte[] oldReport = File.ReadAllBytes(Path.Combine(parent, "manifest.json"));
        string original = File.ReadAllText(published);
        foreach (string invalid in new[] { "<Defs><bad></Defs>", "<Wrong/>" })
        {
            fixture.Add("Modules/A/Data/Defs/A.xml", invalid);
            var error = Assert.Throws<InvalidDataException>(Publish);
            Assert.Contains("Modules/A/Data/Defs/A.xml", error.Message.Replace('\\', '/'));
            Assert.Contains(destination, error.Message);
            if (invalid.Contains("bad"))
            {
                Assert.IsType<System.Xml.XmlException>(error.InnerException);
                Assert.Contains("position", error.Message);
            }
            Assert.Equal(original, File.ReadAllText(published));
            Assert.Equal(oldReport, File.ReadAllBytes(Path.Combine(parent, "manifest.json")));
        }
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Two/></Defs>");
        Publish();
        Assert.Contains("<Two/>", File.ReadAllText(published));
    }

    [Fact]
    public void MalformedCompositionReportsAllDestinations()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><bad></Defs>");
        fixture.Add("Build/Package/Compositions.xml", """
            <Compositions>
              <Part Package="Defs/First.xml" Order="1" Source="Modules/A/Data/Defs/A.xml" Start="1" Count="1"/>
              <Part Package="Defs/Second.xml" Order="1" Source="Modules/A/Data/Defs/A.xml" Start="2" Count="1"/>
            </Compositions>
            """);
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var error = Assert.Throws<InvalidDataException>(() => fixture.Package(layout,
            fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict")));
        Assert.Contains("Defs/First.xml", error.Message);
        Assert.Contains("Defs/Second.xml", error.Message);
        Assert.Contains("Part line", error.Message);
        Assert.IsType<System.Xml.XmlException>(error.InnerException);
    }
    [Theory]
    [InlineData("a.K", "a.k")]
    [InlineData("a.Σ", "a.ς")]
    [InlineData("a.K", "a.k")]
    [InlineData("a.|", "a.:")]
    public void LoadIdsUseOrdinalIgnoreCase(string left, string right)
    {
        bool equals = StringComparer.OrdinalIgnoreCase.Equals(left, right);
        var first = new System.Xml.Linq.XElement("li", "Compatibility/X",
            new System.Xml.Linq.XAttribute("IfModActive", left));
        var second = new System.Xml.Linq.XElement("li", "Compatibility/X",
            new System.Xml.Linq.XAttribute("IfModActiveAll", right));
        Assert.Equal(equals, ProjectLayout.LoadKey(first, "v1.7").Equals(ProjectLayout.LoadKey(second, "v1.7")));
        foreach (string active in new[] { "IfModActive", "IfModActiveAll" })
        {
            var conflict = new System.Xml.Linq.XElement("li", "Compatibility/X",
                new System.Xml.Linq.XAttribute(active, left),
                new System.Xml.Linq.XAttribute("IfModNotActive", right));
            if (equals) Assert.Throws<InvalidDataException>(() => ProjectLayout.LoadKey(conflict, "v1.7"));
            else ProjectLayout.LoadKey(conflict, "v1.7");
        }
    }
    [Theory]
    [InlineData("2147483648", false)]
    [InlineData("second", false)]
    [InlineData("2147483647", false)]
    [InlineData("", false)]
    [InlineData("-1", false)]
    [InlineData("0", false)]
    [InlineData("2147483648", true)]
    [InlineData("second", true)]
    [InlineData("", true)]
    [InlineData("-1", true)]
    [InlineData("0", true)]
    [InlineData(null, true)]
    public void InvalidLoadOrdinalReportsOrigin(string ordinal, bool module)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        string attribute = ordinal == null ? "" : $" Ordinal='{ordinal}'";
        if (module)
        {
            fixture.Add("Build/Package/LoadFolders.template.xml", "<loadFolders><v1.7><li>/</li><li>Conflict</li></v1.7></loadFolders>");
            fixture.Add("Modules/A/Module.xml", $"<Module Schema='1' Id='A'>\n<Map From='Data/Defs/A.xml' To='Compatibility/X/Defs/A.xml'/>\n<Load Version='v1.7' Folder='Compatibility/X'{attribute}/></Module>");
            fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        }
        else fixture.Add("Build/Package/LoadFolders.template.xml",
            $"<loadFolders><v1.7>\n<li>/</li>\n<li{attribute}>Conflict</li></v1.7></loadFolders>");
        var layout = new ProjectLayout(fixture.Root);
        string main = fixture.Add("main.dll", "main"), conflict = fixture.Add("conflict.dll", "conflict");
        var error = Assert.Throws<InvalidDataException>(() => { layout.Discover(); fixture.Package(layout, main, conflict); });
        Assert.Contains("Ordinal", error.Message);
        Assert.Contains(ordinal ?? "missing", error.Message);
        Assert.Contains("v1.7", error.Message);
        Assert.Contains(module ? "Module.xml" : "LoadFolders.template.xml", error.Message);
        Assert.Contains(module ? "Compatibility/X" : "Conflict", error.Message);
        Assert.Contains("line 3", error.Message);
        if (module) Assert.Contains("owner A", error.Message);
    }

    [Theory]
    [InlineData(2147483647, false, false)]
    [InlineData(2147483647, true, false)]
    [InlineData(2147483647, false, true)]
    [InlineData(4, false, false)]
    public void LoadGapReportsOutliers(int position, bool templateOutlier, bool twoOutliers)
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        string extra = twoOutliers ? "\n<li Ordinal='99'>Compatibility/Y</li>" : "";
        fixture.Add("Build/Package/LoadFolders.template.xml",
            $"<loadFolders><v1.7>\n<li>/</li>\n<li Ordinal='{(templateOutlier ? position : 3)}'>Conflict</li>{extra}</v1.7></loadFolders>");
        fixture.Add("Modules/A/Module.xml",
            $"<Module Schema='1' Id='A'>\n<Map From='Data/Defs/A.xml' To='Compatibility/X/Defs/A.xml'/>\n<Load Version='v1.7' Ordinal='{(templateOutlier ? 3 : position)}' Folder='Compatibility/X'/></Module>");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs/>");
        var layout = new ProjectLayout(fixture.Root);
        layout.Discover();
        var error = Assert.Throws<InvalidDataException>(() =>
            fixture.Package(layout, fixture.Add("main.dll", "main"), fixture.Add("conflict.dll", "conflict")));
        Assert.Contains("expected Ordinal 2, got 3", error.Message);
        string origin = templateOutlier
            ? $"{position}: Conflict ({Path.Combine(fixture.Root, "Build/Package/LoadFolders.template.xml")}, line 3)"
            : $"{position}: Compatibility/X ({Path.Combine(fixture.Root, "Modules/A/Module.xml")}, owner A, line 3)";
        Assert.Contains(origin.Replace('\\', '/'), error.Message.Replace('\\', '/'));
        if (twoOutliers)
        {
            string other = $"99: Compatibility/Y ({Path.Combine(fixture.Root, "Build/Package/LoadFolders.template.xml")}, line 4)";
            Assert.Contains(other.Replace('\\', '/'), error.Message.Replace('\\', '/'));
            Assert.True(error.Message.IndexOf("99: Compatibility/Y", StringComparison.Ordinal) <
                error.Message.IndexOf($"{position}: Compatibility/X", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void InvalidOrdinalPreservesPackage()
    {
        using var fixture = new Fixture();
        fixture.PreparePackage();
        string main = fixture.Add("main.dll", "main"), conflict = fixture.Add("conflict.dll", "conflict");
        const string template = "Build/Package/LoadFolders.template.xml";
        const string good = "<loadFolders><v1.7><li>/</li><li>Conflict</li></v1.7></loadFolders>";
        void Publish()
        {
            var layout = new ProjectLayout(fixture.Root);
            layout.Discover();
            fixture.Package(layout, main, conflict);
        }
        fixture.Add(template, good);
        fixture.Module("A");
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><One/></Defs>");
        Publish();
        string package = Path.Combine(fixture.Root, "artifacts/package");
        string manifest = Path.Combine(package, "manifest.json");
        string xml = Path.Combine(package, "RimFactoryEvolved/LoadFolders.xml");
        byte[] beforeManifest = File.ReadAllBytes(manifest), beforeXml = File.ReadAllBytes(xml);
        foreach (string invalid in new[] { "", "-1", "0", "2147483648", "second", "2147483647" })
        {
            fixture.Add(template, $"<loadFolders><v1.7><li>/</li><li Ordinal='{invalid}'>Conflict</li></v1.7></loadFolders>");
            Assert.Throws<InvalidDataException>(Publish);
            Assert.Equal(beforeManifest, File.ReadAllBytes(manifest));
            Assert.Equal(beforeXml, File.ReadAllBytes(xml));
        }
        fixture.Add(template, "<loadFolders><v1.7><li>/</li><li Ordinal='2'>Conflict</li></v1.7></loadFolders>");
        fixture.Module("A", "<Load Version='v1.7' Ordinal='2' Folder='Compatibility/X'/>");
        var duplicate = Assert.Throws<InvalidDataException>(Publish);
        Assert.Contains("LoadFolders.template.xml", duplicate.Message);
        Assert.Contains("Module.xml", duplicate.Message);
        Assert.Equal(beforeManifest, File.ReadAllBytes(manifest));
        Assert.Equal(beforeXml, File.ReadAllBytes(xml));
        fixture.Module("A");
        fixture.Add(template, good);
        fixture.Add("Modules/A/Data/Defs/A.xml", "<Defs><Two/></Defs>");
        Publish();
        Assert.NotEqual(beforeManifest, File.ReadAllBytes(manifest));
        Assert.Contains("Two", File.ReadAllText(Path.Combine(package, "RimFactoryEvolved/Defs/A.xml")));
    }
}
