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
        private void LoadVSIESupport()
        {
            HarmonyPatches.Patch_VSIE_TryDevelopNewTrait.Install(HarmonyInstance);
        }
    }
}
