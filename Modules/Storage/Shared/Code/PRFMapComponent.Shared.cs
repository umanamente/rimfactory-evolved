using ProjectRimFactory.AutoMachineTool;
using System.Collections.Generic;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class PRFMapComponent
    {
        // iHideRightMenus: see HarmonyPatches/PatchStorage.cs
        public HashSet<IntVec3> iHideRightMenus = [];

        private readonly Dictionary<IntVec3, List<HarmonyPatches.IHideItem>> hideItemLocations = new();

        private readonly Dictionary<IntVec3, List<HarmonyPatches.IForbidPawnOutputItem>> forbidPawnOutputItemLocations = new();

        public void RegisterIHideItemPos(IntVec3 pos, HarmonyPatches.IHideItem hideItem)
        {
            if (hideItemLocations.TryGetValue(pos, out var registered))
            {
                registered.Add(hideItem);
            }
            else
            {
                hideItemLocations.Add(pos, [hideItem]);
            }
        }

        public void DeRegisterIHideItemPos(IntVec3 pos, HarmonyPatches.IHideItem hideItem)
        {
            if (hideItemLocations[pos].Count <= 1)
            {
                hideItemLocations.Remove(pos);
            }
            else
            {
                hideItemLocations[pos].Remove(hideItem);
            }

        }

        public void RegisterIForbidPawnOutputItem(IntVec3 pos, HarmonyPatches.IForbidPawnOutputItem forbidPawnOutput)
        {
            if (forbidPawnOutputItemLocations.TryGetValue(pos, out var registered))
            {
                registered.Add(forbidPawnOutput);
            }
            else
            {
                forbidPawnOutputItemLocations.Add(pos, [forbidPawnOutput]);
            }
        }

        public void DeRegisterIForbidPawnOutputItem(IntVec3 pos, HarmonyPatches.IForbidPawnOutputItem forbidPawnOutput)
        {
            if (forbidPawnOutputItemLocations[pos].Count <= 1)
            {
                forbidPawnOutputItemLocations.Remove(pos);
            }
            else
            {
                forbidPawnOutputItemLocations[pos].Remove(forbidPawnOutput);
            }

        }

        private List<HarmonyPatches.IHideItem> CheckIHideItemPos(IntVec3 pos)
        {
            return hideItemLocations.GetValueOrDefault(pos);
        }

        public bool ShouldHideItemsAtPos(IntVec3 pos)
        {
            return CheckIHideItemPos(pos)?.Any(t => t.HideItems) ?? false;
        }

        private List<HarmonyPatches.IForbidPawnOutputItem> CheckIForbidPawnOutputItem(IntVec3 pos)
        {
            return forbidPawnOutputItemLocations.GetValueOrDefault(pos);
        }

        public bool ShouldForbidPawnOutputAtPos(IntVec3 pos)
        {
            return CheckIForbidPawnOutputItem(pos)?.Any(t => t.ForbidPawnOutput) ?? false;
        }

        public void AddIHideRightClickMenu(Building b)
        {
            foreach (var v in b.OccupiedRect())
            {
                iHideRightMenus.Add(v);
            }
        }

        public void RemoveIHideRightClickMenu(Building b)
        {
            foreach (var v in b.OccupiedRect())
            {
                iHideRightMenus.Remove(v);
                foreach (var t in map.thingGrid.ThingsListAt(v))
                {
                    if (t != b && t is IHideRightClickMenu) iHideRightMenus.Add(v);
                }
            }
        }
    }
}
