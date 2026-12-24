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
        private void LoadQualitySupport()
        {
            MethodBase QualityBuilder_pawnCanConstruct = AccessTools.Method("QualityBuilder.QualityBuilder:pawnCanConstruct");
            MethodBase QualityBuilder_getPawnConstructionSkill = AccessTools.Method("QualityBuilder.QualityBuilder:getPawnConstructionSkill");

            if (QualityBuilder_pawnCanConstruct != null && QualityBuilder_getPawnConstructionSkill != null)
            {
                var postfix_pawnCanConstruct = typeof(HarmonyPatches.Patch_QualityBuilder_PawnCanConstruct).GetMethod("Postfix");
                var prefix_getPawnConstructionSkill = typeof(HarmonyPatches.Patch_QualityBuilder_GetPawnConstructionSkill).GetMethod("Prefix");
                this.HarmonyInstance.Patch(QualityBuilder_pawnCanConstruct, null, new HarmonyMethod(postfix_pawnCanConstruct));
                this.HarmonyInstance.Patch(QualityBuilder_getPawnConstructionSkill, new HarmonyMethod(prefix_getPawnConstructionSkill));
                Log.Message("Project Rimfactory - Added Support for QualityBuilder");
            }   
            else
            {
                Log.Warning("Project Rimfactory - Failed to add Support for QualityBuilder");
            }
            
        }
    }
}
