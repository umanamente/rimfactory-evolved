using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common
{
    internal static class CorpseItemRecovery
    {
        internal static bool ShouldStrip(RecipeDef recipe) =>
            recipe.autoStripCorpses && recipe.specialProducts?.Contains(SpecialProductType.Butchery) == true;

        // Machine inputs are despawned, so the vanilla job's map-based Strip cannot drop
        // these objects. Transfer the original items into the machine's output buffer.
        internal static void Collect(Corpse corpse, List<Thing> output)
        {
            if (corpse.InnerPawn is not { } pawn || !corpse.AnythingToStrip()) return;

            CollectEquipment(pawn, output);

            if (pawn.apparel != null)
                foreach (var item in pawn.apparel.WornApparel.Where(item => !pawn.apparel.IsLocked(item)).ToList())
                {
                    pawn.apparel.Remove(item);
                    output.Add(item);
                }

            if (pawn.inventory?.innerContainer is { } inventory)
                foreach (var item in inventory.ToList())
                {
                    inventory.Remove(item);
                    output.Add(item);
                }
        }

        internal static void CollectEquipment(Pawn pawn, List<Thing> output)
        {
            if (pawn.equipment == null) return;
            foreach (var item in pawn.equipment.AllEquipmentListForReading.ToList())
            {
                pawn.equipment.Remove(item);
                output.Add(item);
            }
        }
    }
}
