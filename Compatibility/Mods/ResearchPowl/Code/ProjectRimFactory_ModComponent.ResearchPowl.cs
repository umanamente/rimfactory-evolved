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
        public static System.Reflection.MethodInfo ModSupport_ReserchPowl_ResetLayout = null;

        public static bool ModSupport_ReserchPowl = false;

        private void LoadResearchPowlSupport()
        {
            ModSupport_ReserchPowl_ResetLayout = AccessTools.Method("ResearchPowl.Tree:ResetLayout");
            if (ModSupport_ReserchPowl_ResetLayout != null)
            {
                Log.Message("Project Rimfactory - added Support for ResearchPowl when using Lite Mode");
                ModSupport_ReserchPowl = true;
            }
            else
            {
                Log.Warning("Project Rimfactory - Failed to added Support for ResearchPowl when using Lite Mode");
            }
        }
    }
}
