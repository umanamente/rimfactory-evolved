using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Skins;

// Declares that the mod is a pack. The game reports a mod without any Def, picture or patch as an error.
public sealed class SkinPackDef : Def
{
    public int format;
}

// The pictures of one pack. The game itself does not load the Skin folder,
// so a pack costs no video memory until the player selects it.
internal sealed class SkinPack
{
    private const int Format = 1;
    internal readonly string Id, Name;
    private readonly string folder;

    private SkinPack(ModContentPack mod, string folder)
    {
        Id = mod.PackageIdPlayerFacing;
        Name = mod.Name;
        this.folder = folder;
    }

    private string Find(MachineLookDef machine, string file)
    {
        string path = Path.Combine(folder, "Machines", machine.defName, file);
        return File.Exists(path) ? path : null;
    }

    internal string Texture(MachineLookDef machine, string contentPath) =>
        Find(machine, Path.GetFileName(contentPath) + ".png");

    internal string Shader(MachineLookDef machine, string shader) => Find(machine, shader + ".frag.glsl");

    internal bool Has(MachineLookDef machine) => machine.textures.Any(t => Texture(machine, t) != null)
        || machine.shaders.Any(s => Shader(machine, s) != null);

    private IEnumerable<string> UnknownFolders()
    {
        string machines = Path.Combine(folder, "Machines");
        return Directory.Exists(machines)
            ? Directory.GetDirectories(machines).Select(Path.GetFileName)
                .Where(name => DefDatabase<MachineLookDef>.GetNamedSilentFail(name) == null)
            : [];
    }

    internal static List<SkinPack> FindAll()
    {
        var packs = new List<SkinPack>();
        foreach (var def in DefDatabase<SkinPackDef>.AllDefsListForReading)
        {
            if (def.modContentPack is not { } mod) continue;
            if (def.format == Format)
            {
                var pack = new SkinPack(mod, Path.Combine(mod.RootDir, "Skin"));
                packs.Add(pack);
                foreach (string name in pack.UnknownFolders())
                    Log.Warning($"[RimFactory] Pack \"{mod.Name}\": there is no machine for the folder {name}");
            }
            else Log.Warning($"[RimFactory] {mod.Name} needs pack format {def.format}. This version reads format {Format}.");
        }
        return packs;
    }
}
