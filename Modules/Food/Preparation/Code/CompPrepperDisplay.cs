using UnityEngine;
using Verse;
using Order = ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler.BillReport;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public sealed class CompProperties_PrepperDisplay : CompProperties
    {
        public CompProperties_PrepperDisplay() => compClass = typeof(CompPrepperDisplay);
    }

    public sealed class CompPrepperDisplay : ThingComp
    {
        private Order bound;
        private PrepperCycle cycle;
        private bool wort, pending;
        private Ingredient first, second;

        internal readonly record struct Ingredient(Texture Icon, Color Tint, float Aspect)
        {
            internal static Ingredient For(ThingDef def)
            {
                try
                {
                    var texture = Widgets.GetIconFor(def);
                    if (texture == null || texture == BaseContent.BadTex || texture == BaseContent.WhiteTex ||
                        texture.width < 2 || texture.height < 2) return default;
                    return new Ingredient(texture, def.uiIconColor, (float)texture.width / texture.height);
                }
                catch (System.Exception e)
                {
                    Log.WarningOnce($"[RimFactory] Skipping processor icon for {def.defName}: {e.Message}",
                        2746130 + def.shortHash);
                    return default;
                }
            }
        }

        private void Bind(Order order)
        {
            bound = order;
            first = second = default;
            wort = false;
            var recipe = order.Bill.recipe;
            if (recipe.products != null)
                foreach (var product in recipe.products)
                    if (product.thingDef?.defName == "Wort")
                    {
                        wort = true;
                        return;
                    }

            // Use actual inputs once per order. Filters can allow dozens of alternatives.
            if (order.Selected == null) return;
            foreach (var item in order.Selected)
            {
                var def = item?.def;
                if (def?.category != ThingCategory.Item) continue;
                var ingredient = Ingredient.For(def);
                if (ingredient.Icon == null || ingredient.Icon == first.Icon) continue;
                if (first.Icon == null) first = ingredient;
                else
                {
                    second = ingredient;
                    break;
                }
            }
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (!parent.Spawned) return;
            var machine = (Building_ProgrammableAssembler)parent;
            var order = machine.DisplayOrder;
            bool power = machine.DisplayPowered;
            if (order != bound)
            {
                if (order != null) Bind(order);
                else
                {
                    bound = null;
                    pending = power && machine.AllowProductionThingQueue && machine.BillStack.AnyShouldDoNow;
                }
            }
            if (!cycle.Update(Find.TickManager.TicksGame, order != null, power, pending)) return;

            float progress = order == null ? 1f : CookerTiming.Fraction(order.WorkLeft, order.Bill.recipe.workAmount);
            var state = new Vector4(cycle.Clock / 60f, progress, power ? 1 : 0, wort ? 1 : first.Icon != null ? 2 : 0);
            PrepperGraphics.Draw(drawLoc, parent.def.graphicData.drawSize, state, first, second);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            bound = null;
            first = second = default;
            pending = false;
            cycle = default;
            base.PostDeSpawn(map, mode);
        }
    }

    [StaticConstructorOnStartup]
    internal static class PrepperGraphics
    {
        private static readonly Material Overlay = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Prepper").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("SAL3/smart_prepper_working")
        };
        private static readonly MaterialPropertyBlock Data = new();
        private static readonly int State = Shader.PropertyToID("_Batch");
        private static readonly int Aspect = Shader.PropertyToID("_Aspect");
        private static readonly int First = Shader.PropertyToID("_FirstTex");
        private static readonly int Second = Shader.PropertyToID("_SecondTex");
        private static readonly int FirstColor = Shader.PropertyToID("_FirstTint");
        private static readonly int SecondColor = Shader.PropertyToID("_SecondTint");

        internal static void Draw(Vector3 position, Vector2 size, Vector4 state,
            CompPrepperDisplay.Ingredient first, CompPrepperDisplay.Ingredient second)
        {
            Data.SetVector(State, state);
            Data.SetVector(Aspect, new Vector4(first.Aspect, second.Aspect, 0, 0));
            Data.SetTexture(First, first.Icon ?? BaseContent.WhiteTex);
            Data.SetTexture(Second, second.Icon ?? BaseContent.WhiteTex);
            Data.SetColor(FirstColor, first.Tint);
            Data.SetColor(SecondColor, second.Tint);
            position.y += .06f;
            var matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size.x, 1, size.y));
            Graphics.DrawMesh(MeshPool.plane10, matrix, Overlay, 0, null, 0, Data);
        }
    }
}
