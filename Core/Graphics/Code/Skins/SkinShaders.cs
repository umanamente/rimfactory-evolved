using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Verse;
using Waylith.Rendering;

namespace ProjectRimFactory.Skins;

// Points a registered shader at another fragment file. The engine rebuilds the program in place,
// as it does for -WatchShaders, so the materials stay the same.
internal static class SkinShaders
{
    private static readonly HashSet<string> Replaced = new();

    // The fragment file that the mod ships for the shader.
    internal static string SourceOf(ShaderDef def)
    {
        string file = def.shaderProgram.fragmentShaderFileName;
        if (Path.IsPathRooted(file)) return File.Exists(file) ? file : null;
        string folder = Path.Combine(def.modContentPack.RootDir, "Shaders");
        return Directory.EnumerateFiles(folder, Path.GetFileName(file), SearchOption.AllDirectories).FirstOrDefault();
    }

    // Returns the compiler message if the file cannot be used. An unusable program would be drawn in magenta.
    internal static string Problem(ShaderDef def, string file)
    {
        string vertex = def.shaderProgram.vertexShaderFileName;
        try
        {
            RuntimeShaderCompiler.Compile(ShaderSourceLoader.ReadShaderSource(file), file, "main",
                RuntimeShaderLanguage.Glsl, RuntimeShaderStage.Fragment);
            return ShaderSourceLoader.StageInterfaceErrors(vertex, file).FirstOrDefault();
        }
        catch (System.Exception e)
        {
            return e.Message;
        }
    }

    internal static bool Replace(ShaderDef def, string file)
    {
        var program = new ShaderProgramDefinition();
        foreach (var field in typeof(ShaderProgramDefinition).GetFields(BindingFlags.Instance | BindingFlags.Public))
            field.SetValue(program, field.GetValue(def.shaderProgram));
        program.fragmentShaderFileName = file;
        Replaced.Add(def.defName);
        return Redefine(def, program);
    }

    internal static bool Restore(ShaderDef def) => Replaced.Remove(def.defName) && Redefine(def, def.shaderProgram);

    private static bool Redefine(ShaderDef def, ShaderProgramDefinition program)
    {
        if (ShaderHotReloader.Current == null || !ShaderRegistry.TryResolve(def.defName, out var shader)) return false;
        ShaderHotReloader.Current.Redefine(shader, program, def.shaderKeywords, program.ToPipelineState(),
            def.iconVersion?.defName);
        return true;
    }

    internal static void Reload() => ShaderHotReloader.Current?.RequestReload();
}
