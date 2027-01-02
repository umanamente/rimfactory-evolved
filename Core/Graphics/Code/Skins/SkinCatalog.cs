using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// The groups of the player's window, in their order there.
public enum LookGroup { Production, Industry, Mining, Logistics, Storage, Power, Agriculture, Food, Drones, Infrastructure, Parts }

// What a retexture pack may replace for one machine, or one item, in the player's window.
// The defName is the folder name in the packs, so it must not change.
public sealed class MachineLookDef : Def
{
    public LookGroup group;
    // Names, because some machines exist only with another mod or DLC.
    public List<string> machines = new();
    // Pictures and shaders used by several machines that have rows of their own.
    public bool shared;
    public List<string> textures = new();
    // Names of ShaderDefs. Only the fragment stage can change, because the vertex stage holds the motion.
    public List<string> shaders = new();
    // Drawn parts that the Machine.xml of a pack can hide, and values that it can show. The code of the machine offers them.
    public List<string> parts = new();
    public List<string> values = new();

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

    // The picture that shows the machine in the window. By default its icon in the menu, else its front.
    public string picture;
    internal string Picture => picture ??= new[] { "Icon", "_south", "_north", "" }
        .Select(end => textures.Where(t => t.EndsWith(end, System.StringComparison.Ordinal)).MinBy(t => t.Length))
        .FirstOrDefault(t => t != null) ?? "";

    // Shared parts are shown by the machines that use them.
    private List<MachineLookDef> shownBy;
    internal List<MachineLookDef> ShownBy => shownBy ??= !shared ? [this] : SkinCatalog.Machines
        .Where(l => !l.shared && l.Picture != "" && l.Present.Any(Present.Contains)).Take(4).DefaultIfEmpty(this).ToList();
}

internal static class SkinCatalog
{
    internal static readonly List<MachineLookDef> Machines =
        DefDatabase<MachineLookDef>.AllDefsListForReading.Where(l => l.Present.Count > 0).ToList();

    // A machine's own look comes before the parts that it shares with others.
    private static readonly Dictionary<ThingDef, MachineLookDef> ByMachine = Machines.OrderBy(l => l.shared)
        .SelectMany(l => l.Present.Select(def => (def, l))).GroupBy(p => p.def, p => p.l).ToDictionary(g => g.Key, g => g.First());

    // Null for a thing whose look packs cannot change.
    internal static MachineLookDef LookOf(ThingDef def) => ByMachine.GetValueOrDefault(def);
}
