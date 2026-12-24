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
        private void LoadSimpleFridgeSupport()
        {

                MethodBase SimpleFridge_FridgeUtility_Tick = null;
                Type FridgeUtility = Type.GetType("SimpleFridge.FridgeUtility, SimpleUtilitiesFridge", false);
                if (FridgeUtility != null)
                {
                    SimpleFridge_FridgeUtility_Tick = AccessTools.Method(FridgeUtility, "Tick");
                }
                if (SimpleFridge_FridgeUtility_Tick != null)
                {
                    var postfix = typeof(HarmonyPatches.Patch_FridgeUtility_Tick).GetMethod("Postfix");
                    this.HarmonyInstance.Patch(SimpleFridge_FridgeUtility_Tick, null, new HarmonyMethod(postfix));

                    Log.Message("Project Rimfactory - added Support for Fridge DSU Power using Simple Utilities: Fridge");
                }
                else
                {
                    Log.Warning("Project Rimfactory - Failed to add Support for Fridge DSU Power using Simple Utilities: Fridge");
                }
        }
    }
}
