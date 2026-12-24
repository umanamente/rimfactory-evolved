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
        public static bool ModSupport_SeedsPleaseLite = false;

        private void LoadSeedsLiteSupport()
        {
            ModSupport_SeedsPleaseLite = true;
        }
    }
}
