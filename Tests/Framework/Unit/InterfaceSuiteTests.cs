using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Buffers.Binary;
using System.Text;
using Xunit;
using RimFactory.MachineTests;

namespace ProjectRimFactory.Tests;

public sealed class InterfaceSuiteTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("wrapped/", true)]
    [InlineData("a/", false)]
    public void CatalogZipHasOnePackageRoot(string prefix, bool valid)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var zip = Path.Combine(dir.FullName, "package.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var file in new[] { "LoadFolders.xml", "About/About.xml", "Languages/", "Compatibility/" })
                    archive.CreateEntry(prefix + file);
                if (!valid) archive.CreateEntry("b/LoadFolders.xml");
            }
            var extraction = Path.Combine(dir.FullName, "extracted");
            if (valid)
                Assert.True(File.Exists(Path.Combine(CatalogAudit.ResolvePackage(zip, extraction), "LoadFolders.xml")));
            else
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(zip, extraction));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void CatalogZipRejectsTraversal()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var zip = Path.Combine(dir.FullName, "package.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                archive.CreateEntry("../escape");
            Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(zip, Path.Combine(dir.FullName, "extracted")));
            Assert.False(File.Exists(Path.Combine(dir.FullName, "escape")));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void CatalogSourcesEvaluateBothProjectsWithoutBuildOutputs()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            void Add(string path, string content)
            {
                var file = Path.Combine(dir.FullName, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, content);
            }
            const string project = """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup><Compile Include="Actual.cs"/></ItemGroup></Project>""";
            Add("Build/ProjectRimFactory.csproj", project);
            Add("Build/Actual.cs", "class MainSource {}");
            Add("Compatibility/RimFactory/Conflict/RimFactoryEvolved.Conflict.csproj", project);
            Add("Compatibility/RimFactory/Conflict/Actual.cs", "class ConflictSource {}");
            Add("Build/obj/Release/module-compile.txt", "C:/outdated.cs");
            Add("Build/Unused.cs", "class Unused {}");
            var files = CatalogAudit.CompileSources(dir.FullName);
            Assert.Equal(2, files.Count);
            Assert.All(files, file => Assert.EndsWith("Actual.cs", file));
            File.Delete(Path.Combine(dir.FullName, "Build/Actual.cs"));
            Assert.Contains("Missing", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(dir.FullName)).Message);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("{0} uses {1}", "{1} из {0}", true)]
    [InlineData("{0} uses {1}", "{1} из {1}", false)]
    [InlineData("[PAWN_name] {0:N2}", "{0} [PAWN_pronoun]", true)]
    [InlineData("{PAWN} {count}", "{count} {OTHER}", false)]
    [InlineData("{0} {1}", "{0} {1} {0}", false)]
    public void ParameterInventory(string a, string b, bool equal) =>
        Assert.Equal(equal, CatalogAudit.Parameters(a) == CatalogAudit.Parameters(b));

    [Theory]
    [InlineData("<color=red><b>{0}</b></color>", true)]
    [InlineData("<color=red><b>{0}</color></b>", false)]
    [InlineData("<color =紅色><b>案</b></color>", false)]
    [InlineData("Record {fb640e1a-1021-474b-b4ba-5ffe61bd2649}", true)]
    [InlineData("{0} {1", false)]
    public void MarkupAndLiteralRecordIds(string text, bool valid) =>
        Assert.Equal(valid, CatalogAudit.Balanced(text));

    [Fact]
    public void DetectsDuplicateXmlBrokenSyntaxWrongTextureCaseAndScopeLeaks()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            void Add(string name,string text)
            {
                string file = Path.Combine(dir.FullName,name);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file,text);
            }
            Directory.CreateDirectory(Path.Combine(dir.FullName,"Compatibility"));
            Add("Languages/English/Keyed/a.xml","<LanguageData><Test>{0}</Test></LanguageData>");
            Add("Languages/English/Keyed/b.xml","<LanguageData><Test>{1}</Test></LanguageData>");
            Add("Languages/Russian/Keyed/a.xml","<LanguageData><Test>{2}</Test></LanguageData>");
            Add("Languages/Russian/Keyed/b.xml","<LanguageData>");
            Add("Conflict/Languages/English/Keyed/a.xml","<LanguageData><Test>Independent</Test></LanguageData>");
            Add("Textures/Test/Icon.png","");
            Add("Defs/Test.xml","<Defs><uiIconPath>Test/icon</uiIconPath></Defs>");
            var scan = new CatalogAudit();
            scan.Scan(dir.FullName,null);
            Assert.Single(scan.Errors,e => e.Contains("duplicate"));
            Assert.Contains(scan.Errors,e => e.Contains("arguments"));
            Assert.Contains(scan.Errors,e => e.Contains("Russian/Keyed/b.xml"));
            Assert.Contains(scan.Errors,e => e.Contains("texture path case"));
            Assert.DoesNotContain(scan.Errors,e => e.Contains("Conflict"));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void ProtocolRejectsUnrelatedOrIncompleteRuns()
    {
        var plan = DisplayPlan.All.First();
        string path = Path.GetFullPath("example.dll");
        var request = new UiRequest("run","dir","English",plan,null,"version",path,"mod","probe","harmony");
        var live = new UiResult { RunId = "run", Profile = "dir", Pid = 5, Version = "version", Dll = path,
            Helper = "probe", Hash = "mod", Harmony = "harmony", Language = "English", Mods = DisplayPlan.Active,
            Width = plan.Width, Height = plan.Height, Scale = plan.Scale };
        Assert.Contains("Incomplete",Assert.Throws<InvalidDataException>(() => live.Verify(request,5)).Message);
        Assert.Throws<InvalidDataException>(() => live.Verify(request,6));
        Assert.Throws<InvalidDataException>(() => live.Verify(request with { Hash = "other" },5));
        Assert.Throws<InvalidDataException>(() => live.Verify(request with { Language = "Russian" },5));
        live.Scale = 1.125f;
        Assert.Contains("observed",Assert.Throws<InvalidDataException>(() => live.Verify(request,5)).Message);
    }

    [Fact]
    public void FrameChecksRequireActualContrastInRegion()
    {
        var shot = new Shot("example",1,1,0,0,8,8);
        var png = Sample();
        Assert.Equal(255,FrameCheck.Inspect(png,16,8,shot).Contrast);
        Assert.Throws<InvalidDataException>(() => FrameCheck.Inspect(png,16,8,shot with { X = 8 }));
        Assert.Throws<InvalidDataException>(() => FrameCheck.Inspect(png,16,8,shot with { Y = 1 }));
        Assert.Throws<InvalidDataException>(() => FrameCheck.Inspect(png,8,8,shot));
        Assert.Throws<InvalidDataException>(() => FrameCheck.Inspect(png[..^3],16,8,shot));
        png[30] ^= 1;
        Assert.Throws<InvalidDataException>(() => FrameCheck.Inspect(png,16,8,shot));
    }

    private static byte[] Sample()
    {
        using var data = new MemoryStream();
        data.Write(new byte[] {137,80,78,71,13,10,26,10});
        void Chunk(string name, byte[] payload)
        {
            byte[] size = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(size,payload.Length);
            data.Write(size);
            byte[] chunk = [.. Encoding.ASCII.GetBytes(name),.. payload];
            data.Write(chunk);
            uint crc = uint.MaxValue;
            foreach (var value in chunk)
            {
                crc ^= value;
                for (int i=0;i<8;i++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0);
            }
            BinaryPrimitives.WriteUInt32BigEndian(size,~crc);
            data.Write(size);
        }
        Chunk("IHDR",[0,0,0,16,0,0,0,8,8,2,0,0,0]);
        using var pixels = new MemoryStream();
        using (var stream = new ZLibStream(pixels,CompressionLevel.Fastest))
        {
            byte[] raw = new byte[8 * 49];
            raw[1] = raw[2] = raw[3] = 255;
            stream.Write(raw);
        }
        Chunk("IDAT",pixels.ToArray());
        Chunk("IEND",[]);
        return data.ToArray();
    }

    [Fact]
    public void CatalogUsesHistoricalAliasesAndRetainsUnknownNames()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "Compatibility"));
            void Add(string scope, string type, string name)
            {
                string folder = Path.Combine(dir.FullName, scope, "Languages/English/DefInjected", type);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, name + ".xml"), "<LanguageData><Key>value</Key></LanguageData>");
            }
            Add("", "ThingDef", "canonical");
            Add("", "ThingDefs", "alias");
            Add("", "ExampleCustomDef", "custom");
            Add("", "ExampleCustomDefs", "plural");
            Add("Conflict", "ThingDef", "conflict");
            var audit = new CatalogAudit();
            audit.Scan(dir.FullName, null);
            string error = Assert.Single(audit.Errors);
            Assert.Contains("canonical.xml", error);
            Assert.Contains("alias.xml", error);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("Root/", "Root/Second/")]
    [InlineData("", "Backup/Second/")]
    [InlineData("", "Backup/More/Second/")]
    public void CatalogArchiveRejectsNestedSecondRoot(string prefix, string second)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var zip = Path.Combine(dir.FullName, "package.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                foreach (string root in new[] { prefix, second })
                    foreach (string file in new[] { "LoadFolders.xml", "About/About.xml", "Languages/", "Compatibility/" })
                        archive.CreateEntry(root + file);
            Assert.Contains("multiple package roots",
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(zip, Path.Combine(dir.FullName, "extracted"))).Message);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("Folder/A.xml", "folder/B.xml")]
    [InlineData("Folder", "Folder/A.xml")]
    [InlineData("Folder/A.xml", "Folder")]
    [InlineData("Folder/A.xml", "Folder\\A.xml")]
    [InlineData("Test.xml", "Test.xml.")]
    [InlineData("Test.xml", "CON.xml")]
    public void CatalogArchiveRejectsPathAliasesAndCollisions(string first, string second)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "conflict.zip");
            using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                archive.CreateEntry(first);
                archive.CreateEntry(second);
            }
            var error = Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(path, Path.Combine(dir.FullName, "extracted")));
            Assert.Contains("ZIP", error.Message);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void CatalogDirectoryRejectsNestedPackage()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            foreach (string prefix in new[] { "", "Backup/Second" })
            {
                string root = Path.Combine(dir.FullName, prefix);
                Directory.CreateDirectory(Path.Combine(root, "About"));
                Directory.CreateDirectory(Path.Combine(root, "Languages"));
                Directory.CreateDirectory(Path.Combine(root, "Compatibility"));
                File.WriteAllText(Path.Combine(root, "LoadFolders.xml"), "");
                File.WriteAllText(Path.Combine(root, "About/About.xml"), "");
            }
            Assert.Contains("multiple package roots",
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(dir.FullName, Path.Combine(dir.FullName, "unused"))).Message);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void CheckoutInventoryRejectsMissingRootAndOmittedSource()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            void Add(string path, string content)
            {
                var file = Path.Combine(dir.FullName, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, content);
            }
            Add("Build/Package/Core.xml", "<Module/>");
            Add("Build/Targets/Compilation.targets", "<Project/>");
            Add("Core/Bootstrap/CoreProvider.cs", "class Provider {}");
            var sources = new[] { "Modules", "Compatibility/DLC", "Compatibility/Mods", "Compatibility/Shared", "Compatibility/RimFactory" };
            foreach (var area in sources.Where(area => area != "Modules"))
            {
                Add(area + "/A/Module.xml", "<Module/>");
                Add(area + "/A/Code/A.cs", "class A {}");
            }
            Add("Compatibility/RimFactory/Conflict/Module.xml", "<Module/>");
            Add("Compatibility/RimFactory/Conflict/Code/Conflict.cs", "class Conflict {}");
            const string properties = "<PropertyGroup><TargetFramework>net10.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>";
            Add("Compatibility/RimFactory/Conflict/RimFactoryEvolved.Conflict.csproj",
                $"""<Project Sdk="Microsoft.NET.Sdk">{properties}<ItemGroup><Compile Include="Code/**/*.cs;../../../Core/Bootstrap/CoreProvider.cs"/></ItemGroup></Project>""");
            string main = $"""<Project Sdk="Microsoft.NET.Sdk">{properties}<ItemGroup><Compile Include="../Core/**/*.cs;../Compatibility/**/Code/**/*.cs;../Modules/**/Code/**/*.cs" Exclude="../Compatibility/RimFactory/Conflict/**"/></ItemGroup></Project>""";
            Add("Build/ProjectRimFactory.csproj", main);
            Assert.Contains("Modules", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(dir.FullName, true)).Message);
            Add("Modules/A/Module.xml", "<Module/>");
            Add("Modules/A/Code/A.cs", "class A {}");
            Add("Modules/DataOnly/Module.xml", "<Module/>");
            Assert.Equal(7, CatalogAudit.CompileSources(dir.FullName, true).Count);
            Add("Modules/A/Code/Art/Pretty.cs", "class Pretty {}");
            Add("Modules/Art/Module.xml", "<Module/>");
            Add("Modules/Art/Code/Sub/Art/Paint.cs", "class Paint {}");
            Add("Compatibility/Mods/A/Code/Art/Integration.cs", "class Integration {}");
            Add("Core/Art/Utility.cs", "class Utility {}");
            Add("Compatibility/RimFactory/Conflict/Code/Art/Dialog.cs", "class Dialog {}");
            Add("Modules/A/Graphics/Art/Script.cs", "class Script {}");
            Assert.Equal(12, CatalogAudit.CompileSources(dir.FullName, true).Count);
            Add("Build/ProjectRimFactory.csproj", main.Replace("</ItemGroup>",
                "<Compile Remove=\"../Modules/A/Code/Art/Pretty.cs\"/></ItemGroup>"));
            Assert.Contains("Pretty.cs", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(dir.FullName, true)).Message);
            Add("Modules/A/Graphics/Art/Code/Unexpected.cs", "class Unexpected {}");
            Add("Build/ProjectRimFactory.csproj", main);
            Assert.Contains("Unexpected.cs", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(dir.FullName, true)).Message);
            Add("Build/ProjectRimFactory.csproj", main.Replace(";../Modules/**/Code/**/*.cs", ""));
            Assert.Contains("Incomplete", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(dir.FullName, true)).Message);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void ExternalCatalogWithoutSourceReportsNotScanned()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "Compatibility"));
            foreach (string prefix in new[] { "", "Conflict" })
            {
                string folder = Path.Combine(dir.FullName, prefix, "Languages/English/Keyed");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Test.xml"), "<LanguageData><Test>value</Test></LanguageData>");
            }
            Assert.Equal(0, CatalogAudit.Run(dir.FullName, dir.FullName, null, packageInput: "external.zip"));
            using var report = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "catalogs.json")));
            Assert.Equal("NotScanned", report.RootElement.GetProperty("SourceScan").GetString());
            Assert.Equal("external.zip", report.RootElement.GetProperty("PackageInput").GetString());
            Assert.Equal(System.Text.Json.JsonValueKind.Null, report.RootElement.GetProperty("SourceRoot").ValueKind);
            Assert.Equal(2, report.RootElement.GetProperty("References").EnumerateObject().Count());
            Assert.All(report.RootElement.GetProperty("References").EnumerateObject(), entry => Assert.Equal("NotScanned", entry.Value.GetString()));
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("\\")]
    [InlineData("//")]
    public void CatalogDirectoryNormalizesRootSeparators(string suffix)
    {
        var dir = Directory.CreateTempSubdirectory("rfe path ");
        try
        {
            void AddRoot(string root)
            {
                Directory.CreateDirectory(Path.Combine(root, "About"));
                Directory.CreateDirectory(Path.Combine(root, "Languages"));
                Directory.CreateDirectory(Path.Combine(root, "Compatibility"));
                File.WriteAllText(Path.Combine(root, "LoadFolders.xml"), "");
                File.WriteAllText(Path.Combine(root, "About/About.xml"), "");
            }
            AddRoot(dir.FullName);
            string selected = dir.FullName;
            string input = selected + suffix;
            if (suffix == "\\" && Path.DirectorySeparatorChar != '\\' && Path.AltDirectorySeparatorChar != '\\')
            {
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(input, Path.Combine(dir.FullName, "unused")));
                selected = Path.Combine(dir.FullName, "Literal\\");
                AddRoot(selected);
                input = selected;
            }
            Assert.Equal(selected, CatalogAudit.ResolvePackage(input, Path.Combine(dir.FullName, "unused")));
            AddRoot(Path.Combine(selected, "Backup", "Second"));
            Assert.Contains("multiple package roots",
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(input, Path.Combine(dir.FullName, "unused"))).Message);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("Keyed", "<LanguageData xmlns:y='urn:demo'><y:Probe>value</y:Probe></LanguageData>", true)]
    [InlineData("DefInjected/ThingDefs", "<LanguageData><Probe xmlns='urn:demo'>value</Probe></LanguageData>", true)]
    [InlineData("Keyed", "<LanguageData xmlns:y='urn:demo'><Probe>value</Probe></LanguageData>", false)]
    [InlineData("Keyed", "<LanguageData xmlns='urn:demo'><Probe>value</Probe></LanguageData>", true)]
    public void ExternalLocalizationNamespacePolicy(string kind, string content, bool reject)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "Compatibility"));
            foreach (string prefix in new[] { "", "Conflict" })
            {
                string folder = Path.Combine(dir.FullName, prefix, "Languages/English/Keyed");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Base.xml"), "<LanguageData/>");
            }
            string target = Path.Combine(dir.FullName, "Languages/English", kind, "Namespace.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, content);
            var audit = new CatalogAudit();
            audit.Scan(dir.FullName, null);
            if (reject)
            {
                string message = Assert.Single(audit.Errors);
                Assert.Contains("namespace", message);
                Assert.Contains("urn:demo", message);
                Assert.Contains("Namespace.xml", message);
            }
            else Assert.Empty(audit.Errors);
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData("Notes")]
    [InlineData("Notes/Deep")]
    public void CatalogMarkersRequireAllPackageRootFeatures(string relative)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            void AddRoot(string root)
            {
                Directory.CreateDirectory(Path.Combine(root, "About"));
                Directory.CreateDirectory(Path.Combine(root, "Languages"));
                Directory.CreateDirectory(Path.Combine(root, "Compatibility"));
                File.WriteAllText(Path.Combine(root, "LoadFolders.xml"), "");
                File.WriteAllText(Path.Combine(root, "About/About.xml"), "");
            }
            AddRoot(dir.FullName);
            string other = Path.Combine(dir.FullName, relative);
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "LoadFolders.xml"), "");
            Assert.Equal(dir.FullName, CatalogAudit.ResolvePackage(dir.FullName, Path.Combine(dir.FullName, "unused")));
            AddRoot(other);
            Assert.Contains("multiple package roots",
                Assert.Throws<InvalidDataException>(() => CatalogAudit.ResolvePackage(dir.FullName, Path.Combine(dir.FullName, "unused"))).Message);
        }
        finally { dir.Delete(true); }
    }
    private sealed class CompileInventoryFixture : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("rfe-inventory-").FullName;
        private const string Properties = "<PropertyGroup><TargetFramework>net10.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>";
        public CompileInventoryFixture()
        {
            Add("Build/Package/Core.xml", "<Module/>");
            Add("Build/Targets/Compilation.targets", "<Project/>");
            Add("Core/Bootstrap/CoreProvider.cs", "class Provider {}");
            foreach (string area in new[] { "Modules", "Compatibility/DLC", "Compatibility/Mods", "Compatibility/Shared", "Compatibility/RimFactory" })
            {
                Add(area + "/A/Module.xml", "<Module/>");
                Add(area + "/A/Code/A.cs", "class A {}");
            }
            Add("Compatibility/RimFactory/Conflict/Module.xml", "<Module/>");
            Add("Compatibility/RimFactory/Conflict/Code/Conflict.cs", "class Conflict {}");
            Add("Compatibility/RimFactory/Conflict/RimFactoryEvolved.Conflict.csproj",
                $"""<Project Sdk="Microsoft.NET.Sdk">{Properties}<ItemGroup><Compile Include="Code/**/*.cs;../../../Core/Bootstrap/CoreProvider.cs"/></ItemGroup></Project>""");
            SetCompile();
        }

        public void Add(string path, string content)
        {
            string file = Path.Combine(Root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
        }

        public void SetCompile(string remove = "") =>
            Add("Build/ProjectRimFactory.csproj",
                $"""<Project Sdk="Microsoft.NET.Sdk">{Properties}<ItemGroup><Compile Include="../Core/**/*.cs;../Compatibility/**/Code/**/*.cs;../Modules/**/Code/**/*.cs" Exclude="../Compatibility/RimFactory/Conflict/**"/>{remove}</ItemGroup></Project>""");

        public void Remove(string path) => File.Delete(Path.Combine(Root, path));
        public void Dispose() => Directory.Delete(Root, true);
    }

    [Theory]
    [InlineData("Modules/A/Graphics/Art/Sources/Example", true)]
    [InlineData("Compatibility/Mods/A/Code/Colors", true)]
    [InlineData("Modules/Orphan", false)]
    public void CheckoutRejectsNestedOwners(string directory, bool nested)
    {
        using var fixture = new CompileInventoryFixture();
        fixture.Add(directory + "/Code/Audit.cs", "class Audit {}");
        if (nested) fixture.Add(directory + "/Module.xml", "<Module/>");
        string message = Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message.Replace('\\', '/');
        Assert.Contains(directory, message);
        if (nested)
        {
            Assert.Contains("Nested module", message);
            string owner = directory.StartsWith("Modules/") ? "Modules/A/Module.xml" : "Compatibility/Mods/A/Module.xml";
            Assert.Contains(owner, message);
            fixture.SetCompile($"<Compile Remove='../{directory}/Code/Audit.cs'/>");
            Assert.Contains("Nested module", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message);
        }
        else Assert.Contains("no module owner", message);
    }
    [Theory]
    [InlineData("Modules/A", "Tests/Fixtures/Astra", false, false)]
    [InlineData("Modules/A", "Graphics/Art/Sources/Tests/Astra", true, false)]
    [InlineData("Compatibility/RimFactory/Conflict", "Code/Astra", true, true)]
    [InlineData("Compatibility/RimFactory/Conflict", "Graphics/Art/Sources/Astra", false, true)]
    public void CheckoutRejectsNestedManifestInExcludedTrees(string owner, string nested, bool code, bool conflict)
    {
        using var fixture = new CompileInventoryFixture();
        string child = owner + "/" + nested;
        fixture.Add(child + "/Module.xml", "<Module/>");
        if (code) fixture.Add(child + "/Code/Check.cs", "class Check {}");
        if (code && !conflict)
            fixture.SetCompile($"<Compile Remove='../{child}/Code/Check.cs'/>");
        string message = Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message.Replace('\\', '/');
        Assert.Contains("Nested module", message);
        Assert.Contains(owner + "/Module.xml", message);
        Assert.Contains(child + "/Module.xml", message);
        Assert.Contains(conflict ? "RimFactoryEvolved.Conflict.csproj" : "Build/ProjectRimFactory.csproj", message);
    }

    [Fact]
    public void CheckoutAcceptsNonNestedTestsAndConflictSources()
    {
        using var fixture = new CompileInventoryFixture();
        fixture.Add("Modules/A/Tests/Fixtures/Code/Check.cs", "class Test {}");
        fixture.SetCompile("<Compile Remove='../Modules/A/Tests/**/*.cs'/>");
        fixture.Add("Modules/AB/Module.xml", "<Module/>");
        fixture.Add("Modules/AB/Code/Check.cs", "class Sibling {}");
        fixture.Add("Compatibility/RimFactory/Conflict/Code/Ordinary/Code/Check.cs", "class ExtraConflict {}");
        var sources = CatalogAudit.CompileSources(fixture.Root, true)
            .Select(path => path.Replace('\\', '/')).ToArray();
        Assert.DoesNotContain(sources, path => path.EndsWith("/Tests/Fixtures/Code/Check.cs"));
        Assert.Contains(sources, path => path.EndsWith("/Modules/AB/Code/Check.cs"));
        Assert.Contains(sources, path => path.EndsWith("/Conflict/Code/Ordinary/Code/Check.cs"));
    }

    [Fact]
    public void CheckoutRequiresEffectiveSources()
    {
        using var fixture = new CompileInventoryFixture();
        const string source = "Compatibility/Shared/A/Code/A.cs";
        const string service = "Compatibility/Shared/A/Graphics/Art/Sources/Code/Tool.cs";
        fixture.Remove(source);
        Assert.Contains("Compatibility/Shared", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message);
        fixture.Add(service, "class Tool {}");
        string removeService = $"<Compile Remove='../{service}'/>";
        fixture.SetCompile(removeService);
        Assert.Contains("Compatibility/Shared", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message);
        fixture.Add(source, "class A {}");
        fixture.Add("Compatibility/Shared/DataOnly/Module.xml", "<Module/>");
        Assert.Contains(Path.Combine(fixture.Root, source.Replace('/', Path.DirectorySeparatorChar)), CatalogAudit.CompileSources(fixture.Root, true));
        fixture.SetCompile(removeService + $"<Compile Remove='../{source}'/>");
        Assert.Contains("A.cs", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message);
        fixture.Add("Compatibility/Shared/A/Code/Module.xml", "<Module/>");
        Assert.Contains("Nested module", Assert.Throws<InvalidDataException>(() => CatalogAudit.CompileSources(fixture.Root, true)).Message);
        fixture.Remove("Compatibility/Shared/A/Code/Module.xml");
        fixture.SetCompile(removeService);
        Assert.Equal(7, CatalogAudit.CompileSources(fixture.Root, true).Count);
    }
    [Theory]
    [InlineData("<Other xmlns:y='urn:h'><y:Extra>text</y:Extra></Other>")]
    [InlineData("<Other><Extra>text</Extra></Other>")]
    public void ExternalNonstandardCatalogRootRemainsReview(string content)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "Compatibility"));
            foreach (string prefix in new[] { "", "Conflict" })
            {
                string folder = Path.Combine(dir.FullName, prefix, "Languages/English/Keyed");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Base.xml"), "<LanguageData/>");
            }
            File.WriteAllText(Path.Combine(dir.FullName, "Languages/English/Keyed/Other.xml"), content);
            var audit = new CatalogAudit();
            audit.Scan(dir.FullName, null);
            Assert.Empty(audit.Errors);
            Assert.Contains(audit.Review, note => note.Contains("Other.xml") && note.Contains("non-standard XML root"));
            Assert.Equal(0, CatalogAudit.Run(dir.FullName, dir.FullName, null));
            using var report = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "catalogs.json")));
            Assert.Equal("REVIEW", report.RootElement.GetProperty("Status").GetString());
            var main = report.RootElement.GetProperty("Catalogs").EnumerateArray().Single(row => row.GetProperty("Scope").GetString() == "Main");
            Assert.Equal(!content.Contains("xmlns"), main.GetProperty("Keyed").TryGetProperty("Extra", out _));
        }
        finally { dir.Delete(true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExternalAliasNamespacePair(bool reverse)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(dir.FullName, "Compatibility"));
            foreach (string prefix in new[] { "", "Conflict" })
            {
                string folder = Path.Combine(dir.FullName, prefix, "Languages/English/Keyed");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Base.xml"), "<LanguageData/>");
            }
            string plain = Path.Combine(dir.FullName, "Languages/English/DefInjected", reverse ? "ThingDefs" : "ThingDef");
            string qualified = Path.Combine(dir.FullName, "Languages/English/DefInjected", reverse ? "ThingDef" : "ThingDefs");
            Directory.CreateDirectory(plain);
            Directory.CreateDirectory(qualified);
            File.WriteAllText(Path.Combine(plain, "Sample.xml"), "<LanguageData><UniqueTestX.label>one</UniqueTestX.label></LanguageData>");
            string uri = reverse ? "urn:1" : "urn:0";
            File.WriteAllText(Path.Combine(qualified, "Sample.xml"),
                $"<LanguageData xmlns:y='{uri}'><y:UniqueTestX.label>two</y:UniqueTestX.label><After.label>test</After.label></LanguageData>");
            var audit = new CatalogAudit();
            audit.Scan(dir.FullName, null);
            string error = Assert.Single(audit.Errors);
            Assert.Contains("namespace", error);
            Assert.Contains(uri, error);
            Assert.Contains("Sample.xml:1", error);
            Assert.Contains("UniqueTestX.label", error);
            Assert.Equal(1, CatalogAudit.Run(dir.FullName, dir.FullName, null));
            using var report = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir.FullName, "catalogs.json")));
            var main = report.RootElement.GetProperty("Catalogs").EnumerateArray().Single(row => row.GetProperty("Scope").GetString() == "Main");
            var keys = main.GetProperty("DefInjected");
            Assert.Equal(2, keys.EnumerateObject().Count());
            Assert.Equal("one", keys.GetProperty("ThingDef/UniqueTestX.label").GetString());
            Assert.Equal("test", keys.GetProperty("ThingDef/After.label").GetString());
        }
        finally { dir.Delete(true); }
    }
}
