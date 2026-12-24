using System;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;
using static ProjectRimFactory.Industry.Machines.MachineMotion;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed partial class CompIndustrialDisplay
    {
        private readonly SculpturePlan print = new();
        private PrintImage image, result;
        private Color substance, resultTint;
        private float extent, carriage, reveal;

        internal void ProductOptions(Bill bill, out ThingStyleDef style, out int? index) =>
            print.ProductOptions(bill, out style, out index);

        private void SetSize(ThingDef product)
        {
            var drawing = product?.graphicData?.drawSize ?? Vector2.one;
            var cells = product?.size ?? IntVec2.One;
            extent = 128 * PrintScale(Math.Max(cells.x,cells.z), Math.Max(drawing.x,drawing.y));
        }

        private void ShowOutput(Thing thing)
        {
            result = null;
            if (thing == null) return;
            try
            {
                var item = thing is MinifiedThing wrapped ? wrapped.InnerThing : thing;
                if (item?.def == null) return;
                var material = item.Graphic.MatAt(Rot4.South,item);
                result = PrintImage.For(material?.mainTexture as Texture2D);
                if (result == null) return;
                resultTint = material.color;
                SetSize(item.def);
                if (result != image) image = null;
            }
            catch (Exception e)
            {
                Log.WarningOnce($"[RimFactory] Could not display the finished artwork: {e.Message}", 172057);
            }
        }

        private void Printer(Canvas c, float progress, bool active, bool powered, float dt, bool finished)
        {
            bool running = active && powered;
            if (running) carriage = (carriage + dt * .61f) % 1;
            float p = active ? Math.Min(1,progress/.97f) : 0;
            bool matte = (active || finished) && image == null;
            float fade = matte ? finished && result != null ? Ramp(reveal,0,.28f) : 0 : 1;
            var span = Vector2.zero;
            float y = 167 - extent * p;
            if (matte && fade < 1)
            {
                float scale = extent / 128, height = scale * (finished ? 1 : p);
                var color = substance * 1.46f;
                color.a = (1-fade) * .96f;
                c.Draw(Haze,150-82*scale,167-149*height,164*scale,168*height,1,color);
                span = new Vector2(-.34f, .34f) * extent;
            }
            if (finished && result != null)
            {
                var color = resultTint;
                color.a *= fade;
                result.Draw(c,color,150,167,extent,1,2);
            }
            else if (active && image != null)
            {
                image.Draw(c,substance,150,167,extent,p,2);
                span = image.NozzleSpan(p)*extent;
                y = 167-image.Height(extent)*p;
            }
            Carriage.Draw(c, span, carriage, y, active ? progress : 1, running, fade);
        }

        [StaticConstructorOnStartup]
        private static class Carriage
        {
            private static readonly Mesh Parts = Common.PartMesh.Layers("Printer carriage", 4, 360);
            private static readonly Material Material = Load();
            private static readonly MaterialPropertyBlock Data = new();
            private static readonly int Motion = Shader.PropertyToID("_Motion");
            private static readonly int Edges = Shader.PropertyToID("_Edges");

            private static Material Load()
            {
                Texture2D Part(string name) => ContentFinder<Texture2D>.Get("Industry/Machines/" + name);
                var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Carriage").Shader)
                {
                    mainTexture = Part("Head")
                };
                material.SetTexture("_Off", Part("HeadOff"));
                material.SetTexture("_Soft", Part("HeadSoft"));
                material.SetTexture("_Rail", Part("Rail"));
                material.SetTexture("_RailSoft", Part("RailSoft"));
                material.SetTexture("_Glass", Part("Glass"));
                material.SetTexture("_Glow", Part("Glow"));
                return material;
            }

            internal static void Draw(Canvas canvas, Vector2 span, float clock, float y, float progress,
                bool running, float fade)
            {
                Data.SetVector(Motion, new Vector4(clock, y, progress, fade));
                Data.SetVector(Edges, new Vector4(span.x, span.y, running ? 1 : 0, 0));
                // Sort the transparent carriage after the print and its haze,
                // even though all four layers now share one draw.
                var model = canvas.Model;
                model.m13 += .018f;
                Graphics.DrawMesh(Parts, model, Material, 0, null, 0, Data);
            }
        }
    }
}
