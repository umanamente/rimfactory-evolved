using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// What a retexture pack may replace for one row of the player's table.
// The defName is the folder name in the packs, so it must not change.
public sealed class MachineLookDef : Def
{
    // Names, because some machines exist only with another mod or DLC.
    public List<string> machines = new();
    // Pictures and shaders used by several machines that have rows of their own.
    public bool shared;
    public List<string> textures = new();
    // Names of ShaderDefs. Only the fragment stage can change, because the vertex stage holds the motion.
    public List<string> shaders = new();

    private List<ThingDef> present;
    internal List<ThingDef> Present =>
        present ??= machines.Select(DefDatabase<ThingDef>.GetNamedSilentFail).Where(d => d != null).ToList();

    internal string Title
    {
        get
        {
            string first = Present[0].LabelCap;
            string all = Present.Count > 1 ? "RFE.Looks.Several".Translate(first, Present.Count - 1) : first;
            return shared ? "RFE.Looks.Shared".Translate(all) : all;
        }
    }

    internal Texture Icon => shared && textures.Count > 0 ? ContentFinder<Texture2D>.Get(textures[0]) : Widgets.GetIconFor(Present[0]);
}

internal static class SkinCatalog
{
    internal static readonly List<MachineLookDef> Machines =
        DefDatabase<MachineLookDef>.AllDefsListForReading.Where(l => l.Present.Count > 0).ToList();
}
