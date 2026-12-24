using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Tools;
using Verse;
using Verse.AI;

namespace ProjectRimFactory
{
    public partial class PRFGameComponent
    {
        private List<MemorialEdition> editions = [];

        internal int EditionCount => editions.Count;

        internal List<MemorialProgress> Collections => MemorialProgress.Group(
            ProjectRimFactory_ModComponent.availableSpecialSculptures.Select(s => (s.id, s.CollectionId)),
            editions.Select(e => e.id));

        internal MemorialProgress ProgressFor(string collectionId) => new(
            ProjectRimFactory_ModComponent.availableSpecialSculptures
                .Where(s => s.CollectionId == collectionId).Select(s => s.id),
            editions.Select(e => e.id), collectionId);

        internal MemorialEdition Edition(string id) => editions.Find(e => e.id == id);

        internal SpecialSculpture FindSculpture(int thingId)
        {
            foreach (var edition in editions)
                if (edition.thingId == thingId)
                    return ProjectRimFactory_ModComponent.availableSpecialSculptures.Find(s => s.id == edition.id);
            return null;
        }

        internal bool TryPrintMemorial(Thing item)
        {
            var quality = item.TryGetComp<CompQuality>();
            if (quality?.Quality != QualityCategory.Masterwork) return false;

            var remaining = ProjectRimFactory_ModComponent.availableSpecialSculptures
                .Where(s => Edition(s.id) == null).ToList();
            if (remaining.Count == 0 || !Rand.Chance(0.25f)) return false;

            var design = remaining.RandomElement();
            editions.Add(new MemorialEdition { id = design.id, thingId = item.thingIDNumber });
            quality.SetQuality(QualityCategory.Legendary, ArtGenerationContext.Colony);
            design.ApplyGraphic(item);
            return true;
        }
    }
}
