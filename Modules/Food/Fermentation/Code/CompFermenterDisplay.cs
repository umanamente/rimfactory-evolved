using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public sealed class CompProperties_FermenterDisplay : CompProperties
    {
        public CompProperties_FermenterDisplay() => compClass = typeof(CompFermenterDisplay);
    }

    public sealed class CompFermenterDisplay : ThingComp
    {
        private int nextBillCheck;
        private bool waiting;

        internal FermenterState Read()
        {
            var tank = (Building_ProgrammableAssembler)parent;
            var order = tank.DisplayOrder;
            bool power = tank.DisplayPowered;
            bool queued = tank.GetThingQueue().Count > 0;
            // An idle tank searches for ingredients every 60 ticks. Avoid checking
            // potentially expensive target-count bills on every rendered frame.
            if (!power || order != null || queued || tank.BillStack.Bills.Count == 0)
            {
                waiting = false;
                nextBillCheck = 0;
            }
            else if (Find.TickManager.TicksGame >= nextBillCheck)
            {
                waiting = tank.BillStack.AnyShouldDoNow;
                nextBillCheck = Find.TickManager.TicksGame + 60;
            }
            float? progress = order == null ? null : CookerTiming.Fraction(order.WorkLeft, order.Bill.recipe.workAmount);
            return FermenterState.Read(power, progress, waiting, queued, !tank.AllowProductionThingQueue);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!parent.Spawned) return;
            var state = Read();
            if (!state.Powered && state.Level < 0) return;
            FermenterGraphics.Draw(drawLoc, parent.def.graphicData.drawSize, state);
        }
    }

    [StaticConstructorOnStartup]
    internal static class FermenterGraphics
    {
        private static readonly Material Overlay = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Fermenter").Shader)
        {
            mainTexture = BaseContent.WhiteTex
        };
        private static readonly int State = Shader.PropertyToID("_TankState");
        private static readonly MaterialPropertyBlock Data = new();
        // Match Graphic.DrawWorker's addTopAltitudeBias. One row separates the housings
        // by sin(2°) in depth, so the rear tap must stay closer than that to its tank.
        private static readonly Quaternion Tilt = Quaternion.Euler(Vector3.left * 2f);
        private const float DisplayLift = .01f;

        internal static void Draw(Vector3 position, Vector2 size, FermenterState state)
        {
            Data.SetVector(State, new Vector4(state.Level, (float)state.Lamp, (float)state.Tap, state.Powered ? 1f : 0f));
            // Bound the overlay to the hatch, indicators and faucet on the 1254 px canvas.
            position += Tilt * new Vector3(-61f / 1254 * size.x, DisplayLift, 159f / 1254 * size.y);
            var scale = new Vector3(400f / 1254 * size.x, 1, 832f / 1254 * size.y);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(position, Tilt, scale),
                Overlay, 0, null, 0, Data);
        }
    }
}
