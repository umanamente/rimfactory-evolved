using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    // All three models share one particle mesh, one steam material and cached screen
    // materials. Per-draw uniforms are copied by the renderer at submission.
    [StaticConstructorOnStartup]
    internal sealed class CookerGraphics
    {
        private static readonly Shader DisplayShader = DefDatabase<ShaderTypeDef>.GetNamed("RFE_CookerScreen").Shader;
        private static readonly Shader HeatShader = DefDatabase<ShaderTypeDef>.GetNamed("RFE_CookerHeat").Shader;
        private static readonly Material Steam = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_CookerSteam").Shader);
        private static readonly Mesh Particles = BuildParticles();
        private static readonly Dictionary<Texture, Material> Screens = new();
        private static readonly Material Blank = new(DisplayShader) { mainTexture = BaseContent.WhiteTex };
        private static readonly FieldInfo SubGraphics = typeof(Graphic_Collection).GetField("subGraphics",
            BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MaterialPropertyBlock Display = new(), Heat = new(), Plume = new();
        private static readonly int Level = Shader.PropertyToID("_Progress"), Background = Shader.PropertyToID("_Backdrop"),
            Exit = Shader.PropertyToID("_Exit"), Departed = Shader.PropertyToID("_Departed"),
            Compact = Shader.PropertyToID("_Compact"), Aspect = Shader.PropertyToID("_Aspect"),
            Numbers = Shader.PropertyToID("_Numbers"),
            Clock = Shader.PropertyToID("_Elapsed"), End = Shader.PropertyToID("_Duration"),
            Timing = Shader.PropertyToID("_Flow"), Ports = Shader.PropertyToID("_Ports"),
            Shape = Shader.PropertyToID("_Plume"), Region = Shader.PropertyToID("_Region"),
            Smoke = Shader.PropertyToID("_Smoke"),
            Model = Shader.PropertyToID("_Model");

        // Heat rectangles and vent pairs use the artwork's top-left pixel origin.
        private static readonly CookerGraphics[] Layouts =
        [
            new(CookerModel.Steamer, CookerGlass.Steamer, default,
                new(955,154,973,155), new(475,147,62,.42f), new(1.24f,.58f,.07f,15)),
            new(CookerModel.Range, CookerGlass.Range, new(812,124,424,406),
                new(944,173,1105,176), new(375,112,35,.52f), new(1.07f,.75f,.14f,60)),
            new(CookerModel.Oven, CookerGlass.Oven, new(12,833,1230,420),
                new(320,81,922,81), new(287,111,57,.49f), new(1.15f,.46f,.46f,78))
        ];

        internal static CookerGraphics For(CookerModel model) => Layouts[(int)model];
        private readonly CookerModel model;
        private readonly Vector4 ports, shape, flow, patch;
        private readonly Vector3 screenPos, screenSize, heatPos, heatSize, bodySize;
        internal readonly CookerGlass Glass;
        private Material heat;

        private CookerGraphics(CookerModel model, CookerGlass glass, Vector4 patch,
            Vector4 ports, Vector4 shape, Vector4 flow)
        {
            this.model = model;
            this.ports = ports;
            this.shape = shape;
            this.flow = flow;
            this.patch = patch;
            Glass = glass;
            float u = glass.CellUnitsPerPixel;
            screenPos = new(glass.CenterX, .037f, glass.CenterZ);
            screenSize = new(glass.Width, 1, glass.Height);
            heatPos = new((patch.x + patch.z / 2 - 627) * u, .068f, (627 - patch.y - patch.w / 2) * u);
            heatSize = new(patch.z * u, 1, patch.w * u);
            bodySize = new(glass.Tiles, 1, glass.Tiles);
        }

        internal static Material Icon(RecipeDef recipe, List<Thing> ingredients, ThingDef fallback = null)
        {
            var iconDef = recipe?.UIIconThing ?? fallback;
            Texture icon = iconDef != null ? Widgets.GetIconFor(iconDef) : recipe?.UIIcon;
            // Standard Ideology meal variants are grouped by diet, then by stack size.
            // Keep the recipe icon if the game or another mod supplies a different layout.
            if (ModsConfig.IdeologyActive && ingredients is { Count: > 0 } &&
                iconDef?.graphic is Graphic_MealVariants meals &&
                SubGraphics?.GetValue(meals) is Graphic[] variants && variants.Length is 3 or 6 or 9)
            {
                int group = 2;
                foreach (var ingredient in ingredients)
                {
                    if (FoodUtility.GetFoodKind(ingredient.def) == FoodKind.Meat)
                    {
                        group = 1;
                        break;
                    }
                    if (ingredient.def.IsAnimalProduct) group = 0;
                }
                icon = variants[group * (variants.Length / 3)].MatSingle.mainTexture ?? icon;
            }

            if (icon == null || icon == BaseContent.BadTex) return Blank;
            if (!Screens.TryGetValue(icon, out var material))
            {
                material = new Material(DisplayShader) { mainTexture = icon };
                // Simple meals have the same wide tray as the larger meal textures.
                bool tall = icon.width <= 64 && iconDef != ThingDefOf.MealSimple;
                material.SetFloat("_Tall", tall ? 1f : 0f);
                Screens[icon] = material;
            }
            return material;
        }

        internal void DrawScreen(Vector3 origin, Material screen, bool powered, float progress, Vector4 exit,
            bool departed, bool showProgress)
        {
            Display.SetFloat(Level, showProgress ? progress : 1f);
            Display.SetFloat(Numbers, showProgress ? 1 : 0);
            Display.SetVector(Exit, exit);
            Display.SetFloat(Departed, departed || screen == Blank ? 1 : 0);
            Display.SetFloat(Compact, model == CookerModel.Steamer ? 1 : 0);
            Display.SetFloat(Background, !powered ? 2 : screen == null ? 1 : 0);
            Display.SetFloat(Aspect, Glass.Aspect);
            var matrix = Matrix4x4.TRS(origin + screenPos, Quaternion.identity, screenSize);
            Graphics.DrawMesh(MeshPool.plane10, matrix, screen ?? Blank, 0, null, 0, Display);
        }

        internal void DrawHeat(Vector3 origin, float seconds, float duration, int id, Texture housing)
        {
            if (model != CookerModel.Steamer)
            {
                heat ??= new Material(HeatShader) { mainTexture = housing };
                Heat.SetFloat(Clock, seconds);
                Heat.SetFloat(End, duration);
                Heat.SetFloat(Model, (float)model);
                Heat.SetVector(Region, patch);
                var matrix = Matrix4x4.TRS(origin + heatPos, Quaternion.identity, heatSize);
                Graphics.DrawMesh(MeshPool.plane10, matrix, heat, 0, null, 0, Heat);
            }
            var timing = flow;
            timing.w += id % 997;
            DrawPlume(origin, bodySize, ports, shape, timing, seconds, duration, false);
        }

        internal static void DrawPlume(Vector3 origin, Vector3 bodySize, Vector4 ports, Vector4 shape,
            Vector4 timing, float seconds, float duration, bool smoke)
        {
            Plume.SetFloat(Smoke, smoke ? 1 : 0);
            Plume.SetVector(Ports, ports);
            Plume.SetVector(Shape, shape);
            Plume.SetVector(Timing, timing);
            Plume.SetFloat(Clock, seconds);
            Plume.SetFloat(End, duration);
            var steam = Matrix4x4.TRS(origin + Vector3.up * .092f, Quaternion.identity, bodySize);
            Graphics.DrawMesh(Particles, steam, Steam, 0, null, 0, Plume);
        }

        const int Count = 24;
        static Mesh BuildParticles()
        {
            var vertices = new Vector3[Count * 4];
            var metadata = new Vector2[Count * 4];
            var indices = new int[Count * 6];
            for (int i = 0; i < Count; i++)
            {
                int k = i * 4;
                for (int c = 0; c < 4; c++)
                {
                    vertices[k + c] = new Vector3((c & 1) * 2 - 1, 0, (c >> 1) * 2 - 1);
                    metadata[k + c] = new Vector2(i, (i + .5f) / Count);
                }
                int off = i * 6;
                indices[off] = k; indices[off + 1] = k + 1; indices[off + 2] = k + 2;
                indices[off + 3] = k + 1; indices[off + 4] = k + 3; indices[off + 5] = k + 2;
            }
            return new Mesh
            {
                name = "Shared steam",
                vertices = vertices,
                uv = metadata,
                triangles = indices,
                bounds = new Bounds(Vector3.zero, new Vector3(2.2f, 1, 2.2f))
            };
        }
    }
}
