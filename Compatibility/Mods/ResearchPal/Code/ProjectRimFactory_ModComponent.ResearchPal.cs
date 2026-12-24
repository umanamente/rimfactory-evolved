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
        public static System.Reflection.MethodInfo ModSupport_ReserchPal_ResetLayout = null;

        public static bool ModSupport_ReserchPal = false;

        private void LoadResearchPalSupport()
        {
            ModSupport_ReserchPal_ResetLayout = AccessTools.Method("ResearchPal.Tree:ResetLayout");
            if (ModSupport_ReserchPal_ResetLayout != null)
            {
                Log.Message("Project Rimfactory - added Support for ResearchPal when using Lite Mode");
                ModSupport_ReserchPal = true;
            }
            else
            {
                Log.Warning("Project Rimfactory - Failed to added Support for ResearchPal when using Lite Mode");
            }
        }
    }
}
