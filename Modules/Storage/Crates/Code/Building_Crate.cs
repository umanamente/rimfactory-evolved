using Verse;
using ProjectRimFactory.Storage.Editables;
using UnityEngine;

namespace ProjectRimFactory.Storage
{
    public class Building_Crate : Building_MassStorageUnit
    {
        protected override bool CanStoreMoreItems => Position.GetThingList(Map).Count(t => t.def.category == ThingCategory.Item) < MaxNumberItemsInternal;

        public override string GetITabString(int itemsSelected)
        {
            return "PRFItemsTabLabel_Crate".Translate(StoredItemsCount, ModExtensionCrate.limit, itemsSelected);
        }

        private bool HasChalk => ModExtensionCrate is { chalkLid: CrateLid.Wood or CrateLid.Steel };

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (Spawned && HasChalk)
                CrateChalk.Draw(this, drawLoc);
        }

        protected override string GetUIThingLabel()
        {
            if (HasChalk) return null;
            return "PRFCrateUIThingLabel".Translate(StoredItemsCount, ModExtensionCrate.limit);
        }
    }
}
