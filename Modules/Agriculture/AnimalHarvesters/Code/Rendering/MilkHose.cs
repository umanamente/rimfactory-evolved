using UnityEngine;
using Verse;
using Point = System.Numerics.Vector2;

namespace ProjectRimFactory.AnimalStation
{
    public sealed class MilkingFluidDef : Def
    {
        public ThingDef product;
        public Color color;

        // Resolve once at collection, including custom CompMilkable products.
        internal static Color ColorFor(ThingDef resource)
        {
            foreach (var fluid in DefDatabase<MilkingFluidDef>.AllDefsListForReading)
                if (fluid.product == resource) return fluid.color;
            return new Color(.69f, .79f, .84f);
        }
    }

    internal sealed class MilkHose(Thing station, Pawn animal, int tick, Vector3 socket, Color color)
        : HarvestTool(station, animal, tick, socket, 1u)
    {
        private readonly Color liquid = color;
        // Body-relative offsets in cells. The fluid color follows the product.
        private readonly Point flank = animal.def.defName switch
        {
            "Cow" => new Point(.43f, -.53f),
            "Boomalope" => new Point(.18f, .09f),
            _ => new Point(.18f, -.12f)
        };

        protected override Point Contact(Rot4 facing) => facing == Rot4.West ? flank :
            facing == Rot4.East ? new Point(-flank.X, flank.Y) : new Point(0, -.12f);

        protected override void Render(Vector3 origin, Point delta, int age, int detached) =>
            ShearRenderer.Draw(milking: true, origin, delta, age, detached, Seed, liquid);
    }
}
