using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

// MinifiedThing scales the inner graphic and draws the crate front separately.
// Most models can reuse the construction icon. S.A.L needs its symbol above the arrow.
public sealed class PackedAssemblerGraphic : DefModExtension
{
    public string texPath;

    internal static Graphic For(Thing building)
    {
        if (building.ParentHolder is not MinifiedThing) return null;
        var def = building.def;
        if (def.GetModExtension<PackedAssemblerGraphic>() is not { } packed) return null;
        return GraphicDatabase.Get<Graphic_Single>(packed.texPath ?? def.uiIconPath,
            ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white);
    }
}
