using HarmonyLib;
using RimWorld;
using Verse;

public sealed partial class CompatibilityProbe
{
    private void Storage()
    {
        var asf=AccessTools.TypeByName("AdaptiveStorage.LegacyStorageUtility");
        var slotLimit=asf?.GetMethod("CurrentSlotLimit");
        bool addon=LoadedModManager.RunningModsListForReading.Any(m=>m.PackageId=="adaptive.storage.framework");
        Check(!addon || slotLimit!=null,"ASF capacity implementation actually loaded");
        bool correct=true;
        var shelf=(Building_Storage)Place("Shelf",0,-10);
        int shelfExpected=shelf.MaxItemsInCell * shelf.def.Size.Area;
        int? shelfLimit=slotLimit==null ? null : (int?)slotLimit.Invoke(null,[shelf]);
        Report($"Shelf native={shelfExpected} ASF={shelfLimit}");
        correct &= !addon || shelfLimit==shelfExpected;
        foreach (var (name,x,limit) in new[] {
            ("PRF_DigitalStorageUnit_I",0,768),
            ("PRF_SteelCrate_II",10,64),
            ("PRF_WoodCrate_II",-10,16)
        })
        {
            var store=(Building_Storage)Place(name,x,0);
            store.PostMapInit();
            store.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel,true);
            var type=store.GetType();
            var stored=(List<Thing>)type.GetProperty("StoredItems").GetValue(store);
            var canReceive=type.GetMethod("CanReceiveThing");
            var receive=type.GetMethod("HandleNewItem");
            int? visible=slotLimit==null ? null : (int?)slotLimit.Invoke(null,[store]);
            Report($"{name} nativeLimit={limit} standardMax={store.MaxItemsInCell} ASFslots={visible} initial={stored.Count}");
            for(int i=0;i<12;i++)
            {
                var steel=Place("Steel",x,5+i,75);
                bool accepts=(bool)canReceive.Invoke(store,[steel]);
                if(accepts) receive.Invoke(store,[steel]);
                Report($"{name} stack {i+1} accepted={accepts} stored={stored.Count} at={steel.Position} destroyed={steel.Destroyed}");
            }
            Advance(100);
            Report($"{name} final stacks={stored.Count} units={stored.Sum(t=>t.stackCount)} ASFslots={slotLimit?.Invoke(null,[store])}");
            correct &= stored.Count==12 && stored.Sum(t=>t.stackCount)==900 && (!addon || visible==limit);
        }
        Check(correct,"storage accepts twelve full stacks and the Contents capacity agrees with the native limit");
    }
}
