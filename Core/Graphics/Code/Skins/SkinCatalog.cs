using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Skins;

// What a pack may replace. The trial lists three machines by hand.
// The build should generate the list from Module.xml and the building Defs.
internal sealed class SkinMachine(string key, string label, string[] body, string[] parts, string[] shaders)
{
    internal readonly string Key = key, Label = label;
    // The sides of a body change only together. Otherwise the machine changes its style when turned.
    internal readonly string[] Body = body;
    internal readonly string[] Parts = parts;
    // Names of ShaderDefs. Only the fragment stage can change, because the vertex stage holds the motion.
    internal readonly string[] Shaders = shaders;
    internal IEnumerable<string> Textures => Body.Concat(Parts);
}

internal static class SkinCatalog
{
    internal static readonly SkinMachine[] Machines =
    [
        new("Prime", "S.A.L. prime crafter",
            ["SAL3/Series/Prime_north", "SAL3/Series/Prime_east", "SAL3/Series/Prime_south", "SAL3/Series/Prime_west"],
            ["SAL3/Series/PrimeIcon", "SAL3/Series/PrimePacked"], []),
        new("SalDisplay", "S.A.L. displays", [], ["SAL3/Series/Symbols"], ["RFE_SalDisplay"]),
        new("Belt", "Conveyor belts", [], ["Transit/Belt1", "Transit/Belt2", "Transit/Belt3"], ["RFE_TransitBelt"]),
        new("PulseMkII", "Pulse drill Mk II", ["Industry/DrillT32"],
            ["Industry/Drills/PulseMkIITool", "Industry/Drills/PulseMkIILights", "Industry/Drills/PulseMkIIIcon",
                "Industry/Drills/PulseMkIIPreview"],
            ["RFE_DrillPulseMkIITool", "RFE_DrillPulseMkIIChips", "RFE_DrillPulseMkIILights"])
    ];
}
