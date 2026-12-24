using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class ProjectRimFactory_ModComponent
    {
        private void LoadAdaptiveSupport()
        {
            HarmonyPatches.Patch_AdaptiveStorage_TotalSlots.Install(HarmonyInstance);
        }
    }
}
