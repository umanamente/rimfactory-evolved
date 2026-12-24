using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using ProjectRimFactory.Common;

namespace RimFactory.MachineTests;

/// <summary>
/// Reads the values of descriptions from XML, where the game reads them from loaded Defs.
/// A default from C# isn't visible here, so a field that a description uses has to be set in XML.
/// </summary>
internal sealed class XmlDescriptionFields(XElement def, IReadOnlyDictionary<string, XElement> defs) : IDescriptionFields
{
    /// <summary>The English description. Other languages use the same names and the game's own period names.</summary>
    internal string Fill(string text) => DescriptionValues.Fill(text, this, English);

    public double? Field(string otherDef, string owner, string field)
    {
        var path = field.Split('.');
        var value = Part(otherDef == null ? def : defs.GetValueOrDefault(otherDef), owner)?.Element(path[0])?.Value.Trim();
        if (value == null) return null;
        // Ranges are written as "min~max".
        if (path.Length > 1) value = value.Split('~')[path[1] == "min" ? 0 : ^1];
        return Number(value);
    }

    public double? Skill(string skill)
    {
        var settings = Part(def, "ModExtension_Skills");
        if (settings?.Element("SkillUsage")?.Value.Trim() != "ThisOverrides") return null;
        var record = skill == null ? null : settings.Element("skills")?.Elements("li").FirstOrDefault(e => e.Element("def")?.Value.Trim() == skill);
        return Number((record?.Element("levelInt") ?? settings.Element("BaseSkill"))?.Value);
    }

    private static XElement Part(XElement def, string owner) =>
        new[] { "modExtensions", "comps" }.SelectMany(list => def?.Element(list)?.Elements("li") ?? [])
            .FirstOrDefault(part => part.Attribute("Class")?.Value.Split('.')[^1] == owner);

    private static double? Number(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static string English(DescriptionValueKind kind, double value) => kind switch
    {
        DescriptionValueKind.Percent => DescriptionValues.Percent(value),
        DescriptionValueKind.Period => DescriptionValues.Minutes(value) is { } minutes ? Units(minutes, "minute")
            : DescriptionValues.Hours(value) is >= 24 and var hours ? Units(hours / 24, "day")
            : Units(DescriptionValues.Hours(value), "hour"),
        _ => DescriptionValues.Number(value),
    };

    private static string Units(double count, string unit) =>
        DescriptionValues.Number(count) is "1" ? "1 " + unit : DescriptionValues.Number(count) + " " + unit + "s";
}
