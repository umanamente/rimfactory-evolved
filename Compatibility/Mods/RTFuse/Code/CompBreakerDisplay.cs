using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed class CompProperties_BreakerDisplay : CompProperties
    {
        public CompProperties_BreakerDisplay() => compClass = typeof(CompBreakerDisplay);
        public bool doubleBlade;
        internal Material Atlas, VerticalAtlas;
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
            bool horizontal = parent.Rotation.IsHorizontal;
            string texture = parent.def.graphicData.texPath + "Motion";
            var atlas = horizontal
                ? display.Atlas ??= MachineGraphics.Get(ContentFinder<Texture2D>.Get(texture))
                : (display.VerticalAtlas ??= MachineGraphics.Get(ContentFinder<Texture2D>.Get(texture + "Vertical")));

            var canvas = MachineGraphics.Canvas.Biased(drawLoc, 234 / parent.def.graphicData.drawSize.y);
            var state = new Vector4(step, flick.SwitchIsOn ? 1 : tripped ? -1 : 0, flick.WantsFlick() ? 1 : 0, horizontal ? 10 : 12);
            if (horizontal) canvas.Draw(atlas, 33, 85, 234, 130, 0, surface: state);
            else canvas.Draw(atlas, 85, 33, 130, 234, 0, surface: state);
            if (!BreakerMotion.OpenAt(flick.SwitchIsOn, step)) return;

            display.Sparks ??= MaterialPool.MatFrom(ContentFinder<Texture2D>.Get("Industry/Breakers/ContactSparks"),
                DefDatabase<ShaderTypeDef>.GetNamed("RFE_ContactSparks").Shader, Color.white);
            for (int blade = 0; blade < (display.doubleBlade ? 2 : 1); blade++)
            {
                // Gap centers measured from the sprite center. The vertical gap is shorter and runs straight down.
                float x = 27, y = display.doubleBlade ? -42 + blade * 38 : -27, scale = 1, angle = 0;
                if (!horizontal) (x, y, scale, angle) = (display.doubleBlade ? -21 + blade * 42 : 0, 16, .84f, 56);
                var spark = new Vector4(step - BreakerMotion.Warning, parent.thingIDNumber & 7, blade, 11);
                canvas.Draw(display.Sparks, 150 + x - 56 * scale, 150 + y - 48 * scale, 112 * scale, 96 * scale, 1 + blade,
                    surface: spark, angle: angle);
            }
        }
    }
}
