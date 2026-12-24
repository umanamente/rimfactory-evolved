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
        public static System.Reflection.MethodInfo ModSupport_ResearchTreeContinued_ResetLayout = null;

        public static bool ModSupport_ResearchTreeContinued = false;

        private void LoadResearchTreeSupport()
        {
            ModSupport_ResearchTreeContinued_ResetLayout = AccessTools.Method("FluffyResearchTree.Tree:Reset");
            if (ModSupport_ResearchTreeContinued_ResetLayout != null)
            {
                Log.Message("Project Rimfactory - added Support for Research Tree (Continued) when using Lite Mode");
                ModSupport_ResearchTreeContinued = true;
            }
            else
            {
                Log.Warning("Project Rimfactory - Failed to added Support for Research Tree (Continued) when using Lite Mode");
            }
        }
    }
}
