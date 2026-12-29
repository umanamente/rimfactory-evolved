using ProjectRimFactory.Skins;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    // The website compiles this file too, so that the program for authors of packs draws the same.
    public partial class Building_ProgrammableAssembler
    {
        // The layers of a retexture pack. The assemblers draw theirs with their screens.
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var skin = assemblerDisplay == null && Spawned ? SkinLayers.Of(def) : null;
            if (skin?.Hides("animation") != true) base.DrawAt(drawLoc, flip);
            else
            {
                if (def.drawerType == DrawerType.RealtimeOnly) Graphic.Draw(drawLoc, Rotation, this);
                Comps_PostDraw();
            }
            if (skin == null) return;
            var order = Active ? CurrentBillReport : null;
            skin.Draw(drawLoc, Rotation, order != null ? "working" : this.IsBrokenDown() ? "broken" : Active ? "idle" : "off",
                order?.Progress ?? 0, order == null ? 0 : order.WorkTotal / EffectiveSpeed / GenTicks.TicksPerRealSecond,
                order == null ? null : AssemblerGraphics.Icon(order.Bill.recipe).mainTexture);
        }
    }
}
