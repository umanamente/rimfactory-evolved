using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal static class GroupUi
{
    internal static string T(string key, params NamedArgument[] args) => ("RFE_Group_" + key).Translate(args);
    private static Color Tone(int rgb) => new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    internal static readonly Color Ink = Tone(0x10181E), Panel = Tone(0x19262E), Slate = Tone(0x21323B),
        Border = Tone(0x344851), Paper = Tone(0xF0F4F5), Dim = Tone(0xA0B3BD), Accent = Tone(0x83DECA),
        Amber = Tone(0xEFCB83), Danger = Tone(0xF6A4A2), Selected = Tone(0x294943), Hover = Tone(0x30464F);

    internal static Vector2 Size => new(Math.Min(1150f, UI.screenWidth - 20f), Math.Min(740f, UI.screenHeight - 20f));
    internal static void Box(Rect rect, Color fill) => Widgets.DrawBoxSolidWithOutline(rect, fill, Border);
    internal static void Fill(Rect rect, Color fill) => Widgets.DrawBoxSolid(rect, fill);

    internal static void Label(Rect rect, string text, Color color, GameFont font = GameFont.Small, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
    {
        var oldColor = GUI.color;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        var oldWrap = Text.WordWrap;
        Text.Font = font;
        Text.Anchor = anchor;
        Text.WordWrap = wrap;
        GUI.color = color;
        string shown = wrap ? text : text.Truncate(rect.width);
        Widgets.Label(rect, shown);
        if (shown != text) TooltipHandler.TipRegion(rect, text);
        GUI.color = oldColor;
        Text.Font = oldFont;
        Text.Anchor = oldAnchor;
        Text.WordWrap = oldWrap;
    }

    internal static bool Button(Rect rect, string text, bool primary = false, bool enabled = true, bool danger = false)
    {
        Color fill = primary ? Accent : Mouse.IsOver(rect) && enabled ? Hover : Slate;
        Color label = primary ? Ink : danger ? Danger : Paper;
        if (!enabled) { fill = Panel; label = Dim; }
        Box(rect, fill);
        Label(rect.ContractedBy(5f), text, label, GameFont.Small, TextAnchor.MiddleCenter);
        return enabled && Widgets.ButtonInvisible(rect);
    }

    internal static bool Check(Rect rect, bool value)
    {
        Box(rect, value ? Accent : Ink);
        if (value) Label(rect, "✓", Ink, GameFont.Small, TextAnchor.MiddleCenter);
        return Widgets.ButtonInvisible(rect);
    }

    internal static void Metric(Rect rect, string value, string caption)
    {
        Box(rect, Ink);
        Label(new Rect(rect.x + 10, rect.y + 4, rect.width - 20, 27), value, Paper, GameFont.Medium);
        Label(new Rect(rect.x + 10, rect.y + 31, rect.width - 20, 19), caption, Dim, GameFont.Tiny);
    }

    internal static void Icon(Rect rect, Texture texture)
    {
        if (texture != null) Widgets.DrawTextureFitted(rect, texture, 1f);
    }

    internal static void Product(Rect rect, Bill bill, string extra = null)
    {
        Box(new Rect(rect.x, rect.y + 3, 40, 40), Ink);
        Icon(new Rect(rect.x + 3, rect.y + 6, 34, 34), bill.recipe.ProducedThingDef?.uiIcon ?? BaseContent.BadTex);
        Label(new Rect(rect.x + 48, rect.y, rect.width - 48, 24), bill.LabelCap, Paper);
        if (extra != null) Label(new Rect(rect.x + 48, rect.y + 24, rect.width - 48, 20), extra, Dim, GameFont.Tiny);
    }

    internal static string Mode(Bill bill) => bill is Bill_Production p ? p.repeatMode.LabelCap : bill.GetType().Name;
    internal static string Quantity(Bill bill, int value) => bill is Bill_Production p &&
        (p.repeatMode == BillRepeatModeDefOf.RepeatCount || p.repeatMode == BillRepeatModeDefOf.TargetCount) ? value.ToString() : "∞";

    internal static string StockName(ISlotGroup group) => group switch
    {
        SlotGroup slot => slot.parent.SlotYielderLabel(),
        StorageGroup storage => storage.RenamableLabel,
        _ => T("WholeMap")
    };

    internal static Dictionary<string, string> Describe(Bill bill)
    {
        var filter = bill.ingredientFilter;
        var fields = new Dictionary<string, string>
        {
            [T("Mode")] = Mode(bill),
            [T("JobName")] = bill.LabelCap,
            [T("Ingredients")] = string.Join(", ", filter.AllowedThingDefs.Select(d => d.LabelCap.ToString()).OrderBy(n => n)),
            [T("IngredientQuality")] = filter.AllowedQualityLevels.ToString(),
            [T("Condition")] = filter.AllowedHitPointsPercents.ToString(),
            [T("MentalBreakChance")] = filter.AllowedMentalBreakChance.ToString(),
            [T("SpecialFilters")] = string.Join(", ", DefDatabase<SpecialThingFilterDef>.AllDefs.Where(filter.Allows).Select(d => d.LabelCap.ToString())),
            [T("SearchRadius")] = bill.ingredientSearchRadius.ToString("0.#"),
            [T("Worker")] = $"{bill.PawnRestriction?.LabelShortCap ?? T("AnyWorker")} · {bill.allowedSkillRange}",
            [T("WorkerRules")] = $"{T("Slaves")}: {bill.SlavesOnly} · {T("Mechs")}: {bill.MechsOnly} · {T("NoMechs")}: {bill.NonMechsOnly}",
            [T("Paused")] = bill.suspended ? T("Yes") : T("No"),
            [T("Style")] = $"{bill.style?.LabelCap ?? T("Default")} · {T("GlobalStyle")}: {bill.globalStyle} · {T("Variant")}: {bill.graphicIndexOverride?.ToString() ?? T("Default")}",
            [T("Precept")] = bill.precept?.LabelCap ?? T("Default"),
            [T("Xenogerm")] = bill.xenogerm?.LabelCap ?? T("Default")
        };
        if (bill is Bill_Production p)
        {
            fields[T("Output")] = $"{p.GetStoreMode()?.LabelCap} · {StockName(p.GetSlotGroup())}";
            fields[T("CountStock")] = StockName(p.GetIncludeSlotGroup());
            fields[T("ProductQuality")] = $"{p.qualityRange} · {p.hpRange}";
            fields[T("StockPolicy")] = $"{T("PauseSatisfied")}: { (p.pauseWhenSatisfied ? T("Yes") : T("No")) } · {p.unpauseWhenYouHave}";
            fields[T("ProductRules")] = $"{T("Equipped")}: { (p.includeEquipped ? T("Yes") : T("No")) } · {T("Tainted")}: { (p.includeTainted ? T("Yes") : T("No")) } · {T("AllowedStuff")}: { (p.limitToAllowedStuff ? T("Yes") : T("No")) }";
        }
        return fields;
    }
}
