using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public sealed class CompProperties_GrinderDisplay : CompProperties
    {
        public CompProperties_GrinderDisplay() => compClass = typeof(CompGrinderDisplay);
    }

    public sealed class CompGrinderDisplay : ThingComp
    {
        private GrinderMotion motion;
        private float totalWork;

        internal void Begin(float work)
        {
            totalWork = work;
            motion.Start(Find.TickManager.TicksGame);
        }

        internal void Idle() => motion.Idle(Find.TickManager.TicksGame);
        internal void PowerOff() => motion = default;

        public override void PostExposeData() => Scribe_Values.Look(ref totalWork, "rfeGrinderTotalWork");

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            PowerOff();
            base.PostDeSpawn(map, mode);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var machine = (Building_ProgrammableAssembler)parent;
            if (!machine.Spawned || !machine.DisplayPowered) return;
            int now = Find.TickManager.TicksGame;
            var order = machine.DisplayOrder;
            // A save may resume inside a job, as may a power interruption.
            if (order != null) motion.Start(now);
            if (!motion.Clock(now, out int age, out int coast)) return;
            float progress = order == null ? 1f : CookerTiming.Fraction(order.WorkLeft,
                totalWork > 0 ? totalWork : order.Bill.recipe.workAmount);
            GrinderGraphics.Draw(drawLoc, parent.def.graphicData.drawSize, age, coast, progress);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GrinderGraphics
    {
        private static readonly Material Overlay = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Grinder").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("SAL3/smart_butcher_working")
        };
        private static readonly int Motion = Shader.PropertyToID("_Motion");
        private static readonly int Level = Shader.PropertyToID("_Level");
        private static readonly MaterialPropertyBlock Data = new();

        internal static void Draw(Vector3 position, Vector2 size, int age, int coast, float progress)
        {
            Data.SetVector(Motion, new Vector4(age, coast, 0, 0));
            Data.SetFloat(Level, progress);
            position.y += .06f;
            var matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size.x, 1, size.y));
            Graphics.DrawMesh(MeshPool.plane10, matrix, Overlay, 0, null, 0, Data);
        }
    }
}
