using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed partial class CompIndustrialDisplay
    {
        private float pressPhase;
        private ThingDef plate;

        private void Refine(Canvas canvas, bool active, bool powered, bool broken, float speed, float dt, float progress)
        {
            if (active)
            {
                if (powered && !broken)
                    pressPhase = MachineMotion.AdvanceCycle(pressPhase, dt, speed);

                canvas.Draw(RefineryCycle, 68, 14, 204, 196, 1, surface: new Vector4(pressPhase,0,0,5));
            }
            if (!powered) return;
            bool tiny = Footprint < 33, titled = Titled;
            if (!tiny)
            {
                var product = plate ?? ThingDefOf.Plasteel;
                if (product.uiIcon != null && product.uiIcon != BaseContent.BadTex)
                    canvas.Draw(Get(product.uiIcon), 58, 236, 42, 42, 8, product.uiIconColor);
                else
                    canvas.Draw(Unknown, 58, 236, 42, 42, 8);
            }
            canvas.Draw(White, tiny ? 66 : 111, titled ? 264 : 250, tiny ? 168 : 123,
                titled ? 6 : 12, 9, surface: new Vector4(progress, 0, 0, 4));
        }
    }
}
