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
        //Mod Support
        //Cached MethodInfo as Reflection is Slow
        public static System.Reflection.MethodInfo ModSupport_RrimFridge_GetFridgeCache = null;

        public static System.Reflection.MethodInfo ModSupport_RrimFridge_HasFridgeAt = null;

        public static bool ModSupport_RrimFrige_Dispenser = false;

        private void LoadRimFridgeSupport()
        {
            ModSupport_RrimFridge_GetFridgeCache = AccessTools.Method("RimFridge.FridgeCache:GetFridgeCache");
            ModSupport_RrimFridge_HasFridgeAt = AccessTools.Method("RimFridge.FridgeCache:HasFridgeAt");
            if (ModSupport_RrimFridge_GetFridgeCache != null && ModSupport_RrimFridge_HasFridgeAt != null)
            {
                Log.Message("Project Rimfactory - added Support for shared Nutrient Dispenser with RimFridge Updated");
                ModSupport_RrimFrige_Dispenser = true;
            }
            else
            {
                Log.Warning("Project Rimfactory - Failed to add Support for shared Nutrient Dispenser with RimFridge Updated");
            }

            // if "Simple Utilities: Fridge" and "[KV] RimFridge" are loaded we use "Simple Utilities: Fridge" as it is faster
            if (!ModLister.HasActiveModWithName("Simple Utilities: Fridge"))
            {
                MethodBase RrimFridge_CompRefrigerator_CompTickRare = AccessTools.Method("RimFridge.CompRefrigerator:CompTickRare");

                if (RrimFridge_CompRefrigerator_CompTickRare != null)
                {
                    var postfix = typeof(HarmonyPatches.Patch_CompRefrigerator_CompTickRare).GetMethod("Postfix");
                    this.HarmonyInstance.Patch(RrimFridge_CompRefrigerator_CompTickRare, null, new HarmonyMethod(postfix));

                    Log.Message("Project Rimfactory - added Support for Fridge DSU Power using RimFridge");
                }
                else
                {
                    Log.Warning("Project Rimfactory - Failed to add Support for Fridge DSU Power using RimFridge");
                }
            }



        }
    }
}
