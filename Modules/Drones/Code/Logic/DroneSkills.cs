using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRimFactory.Drones
{
    internal static class DroneSkills
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="skill">Pawn_SkillTracker To Set</param>
        /// <param name="skillRecords">Skill Record Cache</param>
        /// <param name="modExtensionSkills">Optional ModExtension_Skills</param>
        /// <param name="forceUpdate">Enforce a reload of the Skills</param>
        /// <returns>Cache Output</returns>
        public static List<SkillRecord> UpdateSkills(Pawn_SkillTracker skill, List<SkillRecord> skillRecords, 
            ModExtension_Skills modExtensionSkills = null, bool forceUpdate = false)
        {
            if (skillRecords.Count != 0 && !forceUpdate)
            {
                skill.skills = skillRecords;
                return skill.skills;
            }

            foreach (var record in skill.skills)
            {
                record.passion = Passion.None;
                if (record.xpSinceLastLevel > 1f)
                {
                    record.xpSinceMidnight = 100f;
                    record.xpSinceLastLevel = 100f;
                }
                record.levelInt = LevelFor(record.def, modExtensionSkills);
            }

            return skill.skills;
        }

        internal static int LevelFor(SkillDef def, ModExtension_Skills settings)
        {
            if (settings == null) return ReserchSkillModifier.GetResearchSkillLevel();
            return settings.SkillUsage switch
            {
                ModExtension_Skills.enum_ModExtension_SkillsskillUsage.ReserchIsCapping =>
                    Mathf.Clamp(settings.GetSkillLevel(def), 0, ReserchSkillModifier.GetResearchSkillLevel()),
                ModExtension_Skills.enum_ModExtension_SkillsskillUsage.ThisIsCapping =>
                    Mathf.Clamp(ReserchSkillModifier.GetResearchSkillLevel(), 0, settings.GetSkillLevel(def)),
                ModExtension_Skills.enum_ModExtension_SkillsskillUsage.ReserchOverrides =>
                    ReserchSkillModifier.GetResearchSkillLevel(),
                _ => settings.GetSkillLevel(def)
            };
        }
    }
}
