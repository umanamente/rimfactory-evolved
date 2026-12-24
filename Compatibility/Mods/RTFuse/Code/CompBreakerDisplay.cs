using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed class CompProperties_BreakerDisplay : CompProperties
    {
        public CompProperties_BreakerDisplay() => compClass = typeof(CompBreakerDisplay);
        public bool doubleBlade;
        internal Material Atlas;
        internal Material Sparks;
    }

    public sealed class CompBreakerDisplay : ThingComp
    {
        private CompFlickable flick;
        private float changedAt;
        private bool tripped, showingMotion;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            flick = parent.GetComp<CompFlickable>();
            // Reconstruct the resting position without replaying a discharge on load.
            showingMotion = !flick.SwitchIsOn;
            changedAt = Time.realtimeSinceStartup - 1f;
            tripped = false;
        }

        public override void ReceiveCompSignal(string signal)
        {
            if (!parent.Spawned || flick == null ||
                signal is not (CompFlickable.FlickedOffSignal or CompFlickable.FlickedOnSignal)) return;

            // RT Fuse flips the physical switch but leaves the requested state on.
            tripped = !flick.SwitchIsOn && flick.WantsFlick();
            changedAt = Time.realtimeSinceStartup;
            showingMotion = true;
        }

        public override bool DontDrawParent() => parent.Spawned && showingMotion;

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!DontDrawParent()) return;
            float elapsed = Time.realtimeSinceStartup - changedAt;
            int step = BreakerMotion.Step(elapsed);
            if (BreakerMotion.ClosedAt(flick.SwitchIsOn, step))
            {
                showingMotion = false;
                parent.Graphic.Draw(drawLoc, parent.Rotation, parent);
                return;
            }

            var display = (CompProperties_BreakerDisplay)props;
            display.Atlas ??= MachineGraphics.Get(ContentFinder<Texture2D>.Get(parent.def.graphicData.texPath + "Motion"));

            var canvas = new MachineGraphics.Canvas(drawLoc, 234 / parent.def.graphicData.drawSize.y);
            bool horizontal = parent.Rotation.IsHorizontal;
            float angle = horizontal ? 0 : 90;
            var state = new Vector4(step, flick.SwitchIsOn ? 1 : tripped ? -1 : 0, flick.WantsFlick() ? 1 : 0, 10);
            canvas.Draw(display.Atlas, 33, 85, 234, 130, 0, surface: state, angle: angle);
            if (!BreakerMotion.OpenAt(flick.SwitchIsOn, step)) return;

            display.Sparks ??= MaterialPool.MatFrom(ContentFinder<Texture2D>.Get("Industry/Breakers/ContactSparks"),
                DefDatabase<ShaderTypeDef>.GetNamed("RFE_ContactSparks").Shader, Color.white);
            for (int blade = 0; blade < (display.doubleBlade ? 2 : 1); blade++)
            {
                // Gap centers measured from the sprite center. Rotate the offsets with the blades.
                float x = 27, y = display.doubleBlade ? -42 + blade * 38 : -27;
                if (!horizontal) (x, y) = (-y, x);
                var spark = new Vector4(step - BreakerMotion.Warning, parent.thingIDNumber & 7, blade, 11);
                canvas.Draw(display.Sparks, 150 + x - 56, 150 + y - 48, 112, 96, 1 + blade,
                    surface: spark, angle: angle);
            }
        }
    }
}
