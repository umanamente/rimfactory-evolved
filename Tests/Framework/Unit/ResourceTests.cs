using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public class ResourceTests
{
    private static readonly string Root = typeof(ResourceTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    private static IEnumerable<string> Files(string directory, string pattern) =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
            : Enumerable.Empty<string>();

    private static IEnumerable<string> Textures(string layer)
    {
        string dir = Path.Combine(layer, "Textures");
        return Files(dir, "*.png").Select(file => Path.GetRelativePath(dir, file).Replace('\\', '/')[..^4]);
    }

    [Fact]
    public void ProjectListsEveryUnitTest()
    {
        // A file that is missing from the list compiles nowhere, so its tests never run.
        string project = File.ReadAllText(Path.Combine(TestPaths.SourceRoot, "Tests/Projects/Unit/ProjectRimFactory.Tests.csproj"));
        Assert.Empty(new[] { "Core", "Modules", "Compatibility", "Tests/Framework" }
            .SelectMany(folder => Files(Path.Combine(TestPaths.SourceRoot, folder), "*Tests.cs"))
            .Select(path => path.Replace('\\', '/')).Where(path => path.Contains("/Unit/"))
            .Select(Path.GetFileName).Where(name => !project.Contains("/" + name + "\"")));
    }

    [Fact]
    public void TexturePathsResolveWithoutAssetsFromUnrelatedAddons()
    {
        string version = XDocument.Load(Path.Combine(Root, "About", "About.xml"))
            .Root.Element("supportedVersions").Elements("li").Single().Value;
        var layers = XDocument.Load(Path.Combine(Root, "LoadFolders.xml")).Root.Element("v" + version)
            .Elements("li").Select(node => new
            {
                Directory = Path.Combine(Root, node.Value.Trim('/')),
                Packages = ((string)node.Attribute("IfModActive") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            }).ToArray();
        var shared = Textures(Root).Concat(Textures(Path.Combine(Root, version))).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(shared);
        foreach (var layer in layers)
        {
            var textures = new HashSet<string>(shared, StringComparer.Ordinal);
            textures.UnionWith(Textures(layer.Directory));
            foreach (string folder in new[] { "Defs", "Patches" })
            foreach (string file in Files(Path.Combine(layer.Directory, folder), "*.xml"))
            foreach (var tag in XDocument.Load(file).Descendants()
                         .Where(e => e.Name.LocalName is "texPath" or "uiIconPath"))
            {
                string path = tag.Value.Trim();
                if (path == "Things/Mote/Transparent") continue; // Supplied by Core.
                bool Resolves(HashSet<string> names) => names.Contains(path) ||
                    names.Contains(path + "_north") && names.Contains(path + "_east");
                if (Resolves(textures)) continue;

                // A root patch can reference artwork from the add-on that enables its match branch.
                var required = tag.Ancestors("match").Select(branch => branch.Parent)
                    .Where(op => (string)op.Attribute("Class") == "PatchOperationFindMod")
                    .SelectMany(op => op.Elements("mods").Elements("li")).Select(id => id.Value)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                Assert.True(layers.Where(l => l.Packages.Any(required.Contains))
                        .Any(l => Resolves(Textures(l.Directory).ToHashSet(StringComparer.Ordinal))),
                    $"{Path.GetRelativePath(Root, file)}: missing {tag.Name} '{path}'");
            }
        }
    }

    [Fact]
    public void FrostKernelCoversTheSupportedSpriteSize()
    {
        string program = File.ReadAllText(Path.Combine(Root, "Shaders", IcePattern.Kernel));
        Assert.Matches($@"\blocal_size_x\s*=\s*{IcePattern.MaxSide}\b", program);
    }

    [Fact]
    public void MapShaderProgramsAndTheirIncludesResolve()
    {
        string shaders = Path.Combine(Root, "Shaders");
        var programs = Files(Path.Combine(Root, "Defs", "ShaderDefs"), "*.xml")
            .Concat(Files(Path.Combine(Root, "Compatibility"), "*.xml"))
            .SelectMany(file => XDocument.Load(file).Descendants("shaderProgram")).ToArray();
        Assert.NotEmpty(programs);
        var sources = Files(shaders, "*.glsl")
            .ToDictionary(file => Path.GetRelativePath(shaders, file).Replace('\\', '/'), StringComparer.Ordinal);
        foreach (var tag in programs.SelectMany(program => program.Elements())
                     .Where(e => e.Name.LocalName is "vertexShaderFileName" or "fragmentShaderFileName"))
        {
            string file = tag.Value.Trim();
            if (file != "MapWorldUV.vert.glsl") Assert.Contains("Map/" + file, sources.Keys);
        }
        foreach (string file in sources.Values)
        foreach (string line in File.ReadLines(file).Select(text => text.TrimStart()))
            if (line.StartsWith("#include \"", StringComparison.Ordinal))
                Assert.Contains(line.Split('"')[1], sources.Keys);
    }
}
