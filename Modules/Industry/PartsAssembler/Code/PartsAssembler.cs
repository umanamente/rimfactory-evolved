using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed partial class CompIndustrialDisplay
    {
        // Match the recess in Modules/Industry/Shared/Graphics/Art/Scripts/BasicAssembler.js. The map overlay
        // and GUI caption use the same origin in hundredths of a cell.
        private const float PartsScreenTop = 129f;
        private float gearPhase;
        private ThingDef part;

        private void AssembleParts(Canvas canvas, bool active, bool powered, bool broken, float speed, float dt, float progress)
        {
            // The eight-tooth gear is symmetric after a quarter turn. Keep its
            // position during a power cut and between consecutive orders.
            if (active && powered && !broken)
                gearPhase = MachineMotion.AdvanceCycle(gearPhase, dt, speed);
            canvas.Draw(PartsGear, 98, 18, 104, 104, 1, surface: new Vector4(gearPhase,0,0,6));
            if (!powered) return;

            bool showPart = Footprint >= 33 && (active || showingOutput);
            bool titled = Titled;
            if (showPart)
            {
                if (part?.uiIcon != null && part.uiIcon != BaseContent.BadTex)
                    canvas.Draw(Get(part.uiIcon), 44, PartsScreenTop + 15, 71, 71, 8, part.uiIconColor);
                else
                    canvas.Draw(Unknown, 44, PartsScreenTop + 15, 71, 71, 8);
            }
            canvas.Draw(White, showPart ? 123 : 59, PartsScreenTop + (titled ? 61 : 44), showPart ? 126 : 182,
                titled ? 9 : 14, 9, surface: new Vector4(showingOutput ? 1 : progress, 0, 0, 4));
        }
    }
}
