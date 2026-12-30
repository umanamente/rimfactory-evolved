using ProjectRimFactory.Common;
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

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            ((Building_ProgrammableAssembler)parent).LayerLift = FermenterGraphics.HatchLift;
        }

        // Unlike the display, the hatch also belongs to a retexture pack that hides the animation.
        public override void PostDraw()
        {
            base.PostDraw();
            if (parent.Spawned)
                FermenterGraphics.DrawHatch(parent.DrawPos, parent.def.graphicData.drawSize, parent.Graphic.MatAt(parent.Rotation, parent));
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
        private const float DisplayLift = .01f;
        // The tank fills one cell. The rest of the sprite stands in front of the cell behind it, with its wort or another tank.
        private const float BackEdge = .5f - TallTop.Seam;
        private static Mesh hatch, hatchDisplay;

        internal static float HatchLift => AltitudeLayer.ItemImportant.AltitudeFor() - AltitudeLayer.Building.AltitudeFor();

        internal static void DrawHatch(Vector3 position, Vector2 size, Material material)
        {
            position.y = AltitudeLayer.ItemImportant.AltitudeFor();
            Graphics.DrawMesh(hatch ??= Top(0, size.y), Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size.x, 1, size.y)),
                material, 0);
        }

        // The part of a unit plane behind the back edge, for a plane of this height with this offset from the tank.
        private static Mesh Top(float offset, float height)
        {
            float from = (BackEdge - offset) / height;
            var mesh = new Mesh
            {
                name = "RFE tank hatch",
                vertices = [new(-.5f, 0, from), new(-.5f, 0, .5f), new(.5f, 0, .5f), new(.5f, 0, from)],
                uv = [new(0, from + .5f), new(0, 1), new(1, 1), new(1, from + .5f)],
                triangles = [0, 1, 2, 0, 2, 3]
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static void Draw(Vector3 position, Vector2 size, FermenterState state)
        {
            Data.SetVector(State, new Vector4(state.Level, (float)state.Lamp, (float)state.Tap, state.Powered ? 1f : 0f));
            // Bound the overlay to the hatch, indicators and faucet on the 1254 px canvas.
            float up = 159f / 1254 * size.y;
            position += new Vector3(-61f / 1254 * size.x, DisplayLift, up);
            var scale = new Vector3(400f / 1254 * size.x, 1, 832f / 1254 * size.y);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(position, Quaternion.identity, scale),
                Overlay, 0, null, 0, Data);
            position.y = AltitudeLayer.ItemImportant.AltitudeFor() + DisplayLift;
            Graphics.DrawMesh(hatchDisplay ??= Top(up, scale.z), Matrix4x4.TRS(position, Quaternion.identity, scale),
                Overlay, 0, null, 0, Data);
        }
    }
}
