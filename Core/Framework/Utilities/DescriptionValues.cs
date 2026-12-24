using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ProjectRimFactory.Common
{
    internal enum DescriptionValueKind { Number, Percent, Period }

    /// <summary>Reads one field of a building's comps or mod extensions.</summary>
    internal interface IDescriptionFields
    {
        /// <param name="def">Another ThingDef, or null for the described building.</param>
        /// <param name="owner">Class name of the comp or extension, without its namespace.</param>
        /// <param name="field">Field name. A dot leads to a member, such as "range.min".</param>
        double? Field(string def, string owner, string field);

        /// <summary>Level of a skill in ModExtension_Skills, or its base level.</summary>
        /// <param name="skill">Name of the skill, or null for the base level.</param>
        double? Skill(string skill);
    }

    /// <summary>
    /// Replaces names in braces, such as {capacity}, with the values that the building really uses.
    /// This table is the only list of these names. The game reads the fields from loaded Defs,
    /// the documentation and the tests read them from XML.
    /// </summary>
    internal static class DescriptionValues
    {
        private const double TicksPerHour = 2500;
        private static readonly Regex Name = new(@"\{([a-z][A-Za-z]*)\}");

        private static readonly Dictionary<string, (DescriptionValueKind Kind, Func<IDescriptionFields, double?> Read)> Table =
            new(StringComparer.Ordinal)
            {
                ["growth"] = Period(f => f.Field(null, "CultivatorDefModExtension", "GrowRate")),
                ["period"] = Period(f => f.Field(null, "DeepQuarryDefModExtension", "TickCount") * TicksPerHour),
                ["capacity"] = Number(f => f.Field(null, "DefModExtension_Crate", "limit")),
                ["powerPerStack"] = Number(_ => MachineNumbers.StoragePowerPerStack),
                ["craftingSkill"] = Number(f => f.Skill("Crafting")),
                ["cookingSkill"] = Number(f => f.Skill("Cooking")),
                ["artisticSkill"] = Number(f => f.Skill("Artistic")),
                ["miningSkill"] = Number(f => f.Skill("Mining")),
                ["baseSkill"] = Number(f => f.Skill(null)),
                ["basicDroneSkill"] = Number(_ => MachineNumbers.BasicDroneSkill),
                ["improvedDroneSkill"] = Number(_ => MachineNumbers.ImprovedDroneSkill),
                ["advancedDroneSkill"] = Number(_ => MachineNumbers.AdvancedDroneSkill),
                ["drones"] = Number(f => f.Field(null, "CompProperties_Refuelable", "fuelCapacity")
                                         ?? f.Field(null, "DefModExtension_DroneStation", "maxNumDrones")),
                ["workSpeed"] = Number(f => f.Field(null, "AssemblerDefModExtension", "workSpeedBaseFactor")),
                ["beltSpeed"] = Number(f => BeltSpeed(f, "PRF_Conveyor_Simple_I")),
                ["fastBeltSpeed"] = Number(f => BeltSpeed(f, "PRF_Conveyor_Simple_II")),
                ["efficiency"] = (DescriptionValueKind.Percent, f => f.Field(null, "CompProperties_Battery", "efficiency")),
                // Kilowatt-days. The field holds watt-days.
                ["storedEnergy"] = Number(f => f.Field(null, "CompProperties_Battery", "storedEnergyMax") / 1000),
                ["surge"] = Number(f => f.Field(null, "CompProperties_RTFuse", "surgeMitigation")),
            };

        internal static IReadOnlyCollection<string> Names => Table.Keys;

        /// <summary>
        /// Fills in every known name. A name without a value stays as it is, so a missing field is visible.
        /// </summary>
        internal static string Fill(string text, IDescriptionFields fields, Func<DescriptionValueKind, double, string> format)
        {
            if (text == null || text.IndexOf('{') < 0) return text;
            return Name.Replace(text, match =>
                Table.TryGetValue(match.Groups[1].Value, out var entry) && entry.Read(fields) is { } value
                    ? format(entry.Kind, value) : match.Value);
        }

        internal static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        internal static string Percent(double value) => Number(value * 100) + "%";

        /// <summary>Whole minutes of a period below one hour, or null for longer periods.</summary>
        internal static int? Minutes(double ticks) =>
            ticks < TicksPerHour ? (int)Math.Round(ticks * 60 / TicksPerHour) : null;

        internal static double Hours(double ticks) => ticks / TicksPerHour;

        private static double? BeltSpeed(IDescriptionFields fields, string other) =>
            fields.Field(null, "CompProperties_PowerWorkSetting", "floatrange_SpeedFactor.min")
            / fields.Field(other, "CompProperties_PowerWorkSetting", "floatrange_SpeedFactor.min");

        private static (DescriptionValueKind, Func<IDescriptionFields, double?>) Number(Func<IDescriptionFields, double?> read) =>
            (DescriptionValueKind.Number, read);

        private static (DescriptionValueKind, Func<IDescriptionFields, double?>) Period(Func<IDescriptionFields, double?> read) =>
            (DescriptionValueKind.Period, read);
    }
}
