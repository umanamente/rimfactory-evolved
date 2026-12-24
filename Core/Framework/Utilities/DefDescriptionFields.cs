using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace ProjectRimFactory.Common
{
    /// <summary>
    /// Reads values for descriptions from loaded Defs, after patches and mod settings.
    /// Reflection also covers comps from the base game and from mods that this assembly doesn't reference.
    /// </summary>
    internal sealed class DefDescriptionFields : IDescriptionFields
    {
        private readonly ThingDef def;

        private DefDescriptionFields(ThingDef def) => this.def = def;

        /// <summary>
        /// Puts the values into the description. Runs any number of times, because no names are left after the first run.
        /// </summary>
        internal static void Apply(ThingDef def)
        {
            // Blueprints and frames copy the description of the building.
            var source = def.entityDefToBuild as ThingDef ?? def;
            def.description = Fill(def.description, source);
        }

        /// <summary>Puts the values into the entry and the discovery letter of a research project.</summary>
        internal static void Apply(ResearchProjectDef project)
        {
            project.description = Fill(project.description, null);
            project.discoveredLetterText = Fill(project.discoveredLetterText, null);
        }

        /// <summary>Puts the values of a building into any text about it. Without a building only shared numbers are known.</summary>
        internal static string Fill(string text, ThingDef def) =>
            DescriptionValues.Fill(text, new DefDescriptionFields(def), Format);

        public double? Field(string otherDef, string owner, string field)
        {
            var target = otherDef == null ? def : DefDatabase<ThingDef>.GetNamedSilentFail(otherDef);
            object value = Parts(target).FirstOrDefault(part => part.GetType().Name == owner);
            foreach (var member in field.Split('.'))
            {
                value = value?.GetType().GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?.GetValue(value);
            }
            if (value is not IConvertible number) return null;
            // Floats such as 0.9f have to stay 0.9 instead of 0.8999999761581421.
            return number is float single ? (double)(decimal)single : number.ToDouble(null);
        }

        public double? Skill(string skill)
        {
            var settings = def?.GetModExtension<ModExtension_Skills>();
            // With other modes the level follows research, so there is no fixed number to show.
            if (settings is not { SkillUsage: ModExtension_Skills.enum_ModExtension_SkillsskillUsage.ThisOverrides }) return null;
            var level = skill == null ? null : settings.skills?.FirstOrDefault(record => record.def?.defName == skill);
            return level?.levelInt ?? settings.BaseSkill;
        }

        private static IEnumerable<object> Parts(ThingDef def)
        {
            if (def == null) yield break;
            foreach (var part in def.modExtensions ?? []) yield return part;
            foreach (var part in def.comps ?? []) yield return part;
        }

        // The game translates periods with the right plural for the language, but it has no minutes.
        private static string Format(DescriptionValueKind kind, double value) => kind switch
        {
            DescriptionValueKind.Percent => DescriptionValues.Percent(value),
            DescriptionValueKind.Period => DescriptionValues.Minutes(value) is { } minutes
                ? "PRF_DescriptionPeriodMinutes".Translate(minutes).ToString()
                : ((int)Math.Round(value)).ToStringTicksToPeriod(),
            _ => DescriptionValues.Number(value),
        };
    }
}
