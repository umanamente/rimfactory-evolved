using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{

    public interface IAssemblerQueue
    {
        Map Map { get; }
        List<Thing> GetThingQueue();
    }



    [HarmonyPatch(typeof(ResourceCounter), "UpdateResourceCounts")]
    class Patch_UpdateResourceCounts_AssemblerQueue
    {

        // ReSharper disable once InconsistentNaming
        // ReSharper disable once UnusedParameter.Local
        // ReSharper disable once UnusedMember.Local
        static void Postfix(ResourceCounter __instance, Dictionary<ThingDef, int> ___countedAmounts, Map ___map)
        {
            var component = PatchStorageUtil.GetPRFMapComponent(___map);
            component?.QueuedInCounter.Clear();
            component?.ArchivedInCounter.Clear();
            var gameComponent = Current.Game.GetComponent<PRFGameComponent>();
            for (var i = 0; i < gameComponent.AssemblerQueue.Count; i++)
            {
                var currentQueue = gameComponent.AssemblerQueue[i];
                
                //Don't count Recorces of other maps
                if (currentQueue.Map != ___map) continue;
                foreach (var heldThing in currentQueue.GetThingQueue())
                    if (Add(___countedAmounts, heldThing)) component?.QueuedInCounter.Add(heldThing.thingIDNumber);
            }

            if (component == null) return;
            if (ProjectRimFactory_ModSettings.CountArchive)
                Storage.ArchiveStock.AddTo(___countedAmounts, component.ArchivedInCounter, ___map);

            if (!ProjectRimFactory_ModSettings.CountBeltCargo) return;
            foreach (var belt in component.Belts)
                foreach (var item in belt.CountedCargo)
                    Add(___countedAmounts, item);
        }

        private static bool Add(Dictionary<ThingDef, int> countedAmounts, Thing item)
        {
            var innerIfMinified = item.GetInnerIfMinified();
            //Added Should Count Checks
            //EverStorable is form HeldThings
            //Fresh Check is from ShouldCount (maybe we can hit that via harmony/reflection somhow)
            if (!innerIfMinified.def.EverStorable(false) || innerIfMinified.IsNotFresh()) return false;
            //Causes an error otherwise #345 (seems to be clothing that causes it)
            if (!countedAmounts.ContainsKey(innerIfMinified.def)) return false;
            countedAmounts[innerIfMinified.def] += innerIfMinified.stackCount;
            return true;
        }
    }
}
