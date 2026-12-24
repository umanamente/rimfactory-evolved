using System;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;

namespace ProjectRimFactory.Industry.Machines
{
    internal static class Mason
    {
        internal readonly record struct Stone(Color Base, Color Light)
        {
            internal Vector4 Surface => new(Light.r, Light.g, Light.b, 1);
        }

        private sealed class SampledStone(Texture2D texture)
        {
            internal readonly Stone Value = Measure(texture);
        }
        private static readonly ConditionalWeakTable<Texture2D, SampledStone> Samples = new();
        private static readonly Stone Neutral = new(new Color(.65f,.65f,.65f), new Color(.8f,.8f,.8f));

        internal static Stone Sample(Thing item)
        {
            if (item == null) return Neutral;
            var material = item.Graphic.MatSingleFor(item);
            var tint = material?.color ?? item.DrawColor;
            var sample = material?.mainTexture is Texture2D tex
                ? Samples.GetValue(tex, static key => new SampledStone(key)).Value : Neutral;
            return new Stone(sample.Base * tint, sample.Light * tint);
        }

        private static Stone Measure(Texture2D texture)
        {
            if (!texture.isReadable || texture.width > 2048 || texture.height > 2048) return Neutral;
            if (!StonePalette.TryMeasure(TexturePixels.Read(texture, 0, out _), out var body, out var light))
                return Neutral;
            return new Stone(new Color(body.X, body.Y, body.Z), new Color(light.X, light.Y, light.Z));
        }

        [StaticConstructorOnStartup]
        private static class Bed
        {
            internal static readonly Material Material = Load();
            // Four products, four offcuts, seven score marks, two blades and the press.
            internal static readonly Mesh Pieces = Common.PartMesh.Layers("Stone cutting bed", 18, 360);
            internal static readonly int Cut = Shader.PropertyToID("_Cut");
            internal static readonly int Tint = Shader.PropertyToID("_Tint");
            internal static readonly int Light = Shader.PropertyToID("_Light");
            internal static readonly MaterialPropertyBlock Data = new();

            private static Material Load()
            {
                var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Stone").Shader);
                Texture2D Part(string name) => ContentFinder<Texture2D>.Get("Industry/Machines/" + name);
                material.mainTexture = Part("whole");
                material.SetTexture("_First", Part("first"));
                material.SetTexture("_Core", Part("core"));
                material.SetTexture("_Half", Part("halfL"));
                material.SetTexture("_Block", Part("nw"));
                material.SetTexture("_Left", Part("chipL"));
                material.SetTexture("_Right", Part("chipR"));
                material.SetTexture("_Cap", Part("cap"));
                material.SetTexture("_Sole", Part("sole"));
                material.SetTexture("_Blade", Part("Blade"));
                material.SetTexture("_Press", Part("Press"));
                return material;
            }
        }

        internal static void Draw(Canvas c, Stone tone, MasonStroke stroke, float progress, bool working)
        {
            Bed.Data.SetVector(Bed.Cut, new Vector4(working ? stroke.Phase(progress) : -1, stroke.From, stroke.Target, 0));
            Bed.Data.SetVector(Bed.Tint, tone.Base);
            Bed.Data.SetVector(Bed.Light, tone.Surface);
            Graphics.DrawMesh(Bed.Pieces, c.Model, Bed.Material, 0, null, 0, Bed.Data);
        }
    }
}
