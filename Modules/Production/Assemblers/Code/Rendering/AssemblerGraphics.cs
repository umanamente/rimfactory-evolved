using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    [StaticConstructorOnStartup]
    internal static class AssemblerGraphics
    {
        private const string Folder = "SAL3/Displays/";
        private static readonly Shader ShaderProgram = DefDatabase<ShaderTypeDef>.GetNamed("RFE_AssemblerDisplay").Shader;
        private static readonly Dictionary<Texture, Material> Icons = new();
        private static readonly Material Catalog = Load("Catalog");
        private static readonly Material[] Network = LoadSteps("Network", 8);
        private static readonly Material[] Crystal = LoadSteps("Crystal", 8);
        private static readonly Material[] Arrows = LoadSteps("Speed", 5);
        private static readonly MaterialPropertyBlock Data = new();
        private static readonly int Mode = Shader.PropertyToID("_Mode"), Aspect = Shader.PropertyToID("_Aspect"),
            Progress = Shader.PropertyToID("_Progress"), Sweep = Shader.PropertyToID("_Sweep");

        // Rectangles are measured in the SVG's 240-unit top-left coordinate system.
        private readonly struct Panel(float x, float y, float w, float h, float tiles, float height = .059f)
        {
            internal readonly float Ratio = w / h;
            private readonly Vector3 offset = new((x + .5f * w - 120) * tiles / 240, height, (120 - y - .5f * h) * tiles / 240);
            private readonly Vector3 scale = new(w * tiles / 240, 1, h * tiles / 240);

            internal void Draw(Vector3 origin, Material material)
            {
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(origin + offset, Quaternion.identity, scale),
                    material, 0, null, 0, Data);
            }
        }

        private static readonly Panel[] Screens =
        [
            new(49, 27, 142, 103, 3), new(45, 27, 150, 95, 3),
            new(41, 25, 158, 91, 3), new(49, 26, 142, 99, 3)
        ];
        // North, east, south and mirrored east. Keep the contents upright.
        private static readonly Panel[] CaseScreens =
        [
            new(54, 69, 132, 115, 1), new(56, 54, 115, 132, 1),
            new(54, 56, 132, 115, 1), new(69, 54, 115, 132, 1)
        ];
        private static readonly Panel Lamps = new(20, 119, 200, 94, 3, .066f);

        private static Material Load(string name) =>
            new(ShaderProgram) { mainTexture = ContentFinder<Texture2D>.Get(Folder + name) };

        private static Material[] LoadSteps(string prefix, int count)
        {
            var steps = new Material[count];
            for (int i = 0; i < count; i++) steps[i] = Load(prefix + (i + 1));
            return steps;
        }

        internal static Material Icon(RecipeDef recipe)
        {
            Texture texture = recipe.UIIconThing is { } item ? Widgets.GetIconFor(item) : recipe.UIIcon;
            if (texture == null || texture == BaseContent.BadTex) return Catalog;
            if (!Icons.TryGetValue(texture, out var material))
                Icons[texture] = material = new Material(ShaderProgram) { mainTexture = texture };
            return material;
        }

        internal static void DrawCatalog(Vector3 origin, Rot4 rotation) =>
            DrawScreen(origin, rotation, AssemblerModel.Database, Catalog, 0, true);

        internal static void DrawScreen(Vector3 origin, Rot4 rotation, AssemblerModel model, Material icon,
            float progress, bool standby = false)
        {
            var panel = model == AssemblerModel.Database ? CaseScreens[rotation.AsInt] : Screens[(int)model];
            Data.SetFloat(Mode, standby ? 1 : 0);
            Data.SetFloat(Aspect, panel.Ratio);
            Data.SetFloat(Progress, progress);
            panel.Draw(origin, icon);
        }

        internal static void DrawSignal(Vector3 origin, AssemblerModel model, int level, float sweep)
        {
            var steps = model switch
            {
                AssemblerModel.Adaptive => Network,
                AssemblerModel.Improved => Crystal,
                _ => Arrows
            };
            Data.SetFloat(Mode, level < 8 ? 2 : model == AssemblerModel.Adaptive ? 3 : 4);
            Data.SetFloat(Sweep, sweep);
            Lamps.Draw(origin, steps[level - 1]);
        }
    }
}
