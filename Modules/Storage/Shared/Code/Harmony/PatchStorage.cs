using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    
    class Patch_Building_Storage_HaulDestinationEnabled
    {
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Building_Storage __instance, out bool __result)
        {
            __result = false;
            if (!PatchStorageUtil.SkippAcceptsPatch && ((__instance as IForbidPawnInputItem)?.ForbidPawnInput ?? false))
            {
                return false;
            }
            return true;
        }
    }
    
    class Patch_ForbidUtility_IsForbidden
    {
        // ReSharper disable once UnusedMember.Local
        // ReSharper disable once UnusedParameter.Local
        static bool Prefix(Thing t, Pawn pawn, out bool __result)
        {
            __result = true;

            Map thingmap = t?.Map;
            if (thingmap != null && t.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(thingmap)?.ShouldForbidPawnOutputAtPos(t.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }

    // TODO Check if we still need that in 1.5
    class Patch_Building_Storage_Accepts
    {
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Building_Storage __instance, Thing t, out bool __result)
        {
            __result = false;
            //Check if pawn input is forbidden
            if (!PatchStorageUtil.SkippAcceptsPatch && ((__instance as IForbidPawnInputItem)?.ForbidPawnInput ?? false))
            {
                //#699 #678
                //This check is needed to support the use of the Limit function for the IO Ports
                if (__instance.Position != t.Position) 
                {
                    return false;
                }
            }
            return true;
        }
    }


    class Patch_FloatMenuMakerMap_GetProviderOptions
    {
        static void Prefix(FloatMenuContext context)
        {
            var cell = context.ClickedCell;
            if (!context.map.GetComponent<PRFMapComponent>().iHideRightMenus.Contains(cell)) return;

            foreach (var thing in cell.GetThingList(context.map))
            {
                if (thing is not Building building || building is not IHideRightClickMenu { HideRightClickMenus: true }) continue;

                // Keep vanilla building, pawn and cell orders. Skip only the hidden item targets.
                var footprint = building.OccupiedRect();
                context.ClickedThings.RemoveAll(t => t.def.category == ThingCategory.Item && footprint.Contains(t.Position));
                break;
            }
        }
    }

    class Patch_Thing_DrawGUIOverlay
    {
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Thing __instance)
        {
            if (__instance.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(__instance.Map)?.ShouldHideItemsAtPos(__instance.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }

    class Patch_ThingWithComps_DrawGUIOverlay
    {
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Thing __instance)
        {
            if (__instance.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(__instance.Map)?.ShouldHideItemsAtPos(__instance.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }

    class Patch_Thing_Print
    {
        // ReSharper disable once UnusedParameter.Local
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Thing __instance, SectionLayer layer)
        {
            if (__instance.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(__instance.Map)?.ShouldHideItemsAtPos(__instance.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }

    class Patch_MinifiedThing_Print
    {
        // ReSharper disable once UnusedParameter.Local
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(Thing __instance, SectionLayer layer)
        {
            if (__instance.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(__instance.Map)?.ShouldHideItemsAtPos(__instance.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }
    
    class Patch_CompAssignableToPawn_DrawGUIOverlay
    {
        // ReSharper disable once UnusedParameter.Local
        // ReSharper disable once UnusedMember.Local
        static bool Prefix(CompAssignableToPawn __instance)
        {
            if (__instance.parent.def.category == ThingCategory.Item)
            {
                if (PatchStorageUtil.GetPRFMapComponent(__instance.parent.Map)?.ShouldHideItemsAtPos(__instance.parent.Position) ?? false)
                {
                    return false;
                }
            }
            return true;
        }
    }


    static class PatchStorageUtil
    {
        static PatchStorageUtil()
        {
            MapComps = new Dictionary<Map, PRFMapComponent>();
        }
        
        private static readonly Dictionary<Map, PRFMapComponent> MapComps;
        public static bool SkippAcceptsPatch = false;
        
        
        // ReSharper disable once InconsistentNaming
        public static PRFMapComponent GetPRFMapComponent(Map map)
        {
            PRFMapComponent outVal = null;
            if (map is not null && !MapComps.TryGetValue(map, out outVal))
            {
                outVal = map.GetComponent<PRFMapComponent>();
                MapComps.Add(map, outVal);
            }
            return outVal;
        }

        public static T Get<T>(Map map, IntVec3 pos) where T : class
        {
            return pos.IsValid ? pos.GetFirst<T>(map) : null;
        }
    }

    public interface IHideItem
    {
        bool HideItems { get; }
    }

    public interface IForbidPawnOutputItem
    {
        bool ForbidPawnOutput { get; }
    }

    public interface IForbidPawnInputItem : ISlotGroupParent, IHaulDestination
    {
        bool ForbidPawnInput { get; }
    }
}
