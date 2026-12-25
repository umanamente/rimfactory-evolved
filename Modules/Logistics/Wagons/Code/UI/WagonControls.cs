using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.Wagons;

[StaticConstructorOnStartup]
internal static class WagonTextures
{
    private static readonly Dictionary<Module, Texture2D> modules = Enum.GetValues<Module>()
        .ToDictionary(m => m, m => ContentFinder<Texture2D>.Get("Wagons/Module" + m));
    internal static Texture2D Of(Module module) => modules[module];

    private static readonly Dictionary<int, Texture2D> discs = [];
    /// <summary>A white disc with a smooth edge. Its quarters are the round corners of the boxes.</summary>
    internal static Texture2D Disc(int radius)
    {
        if (discs.TryGetValue(radius, out var disc) && disc) return disc;
        int size = radius * 2;
        disc = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "RFE disc", wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                float far = new Vector2(x + .5f - radius, y + .5f - radius).magnitude;
                disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - far + .5f)));
            }
        disc.Apply(false, true);
        return discs[radius] = disc;
    }
}

// Colours, texts and controls of the wagon window.
internal sealed partial class WagonWindow : ITypingWindow
{
    private static Color Tone(int value) => new((value >> 16) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);
    private static readonly Color Deep = Tone(0x111B21), Well = Tone(0x17232A), Pane = Tone(0x22313A), Line = Tone(0x3D515C),
        Edge = Tone(0x5A717C), Key = Tone(0x2A3C46), KeyHot = Tone(0x345061), Paper = Tone(0xEBF1F2), Soft = Tone(0xA9BBC3),
        Mint = Tone(0x62DCC2), Amber = Tone(0xFFC061), Volt = Tone(0x5BD0F5), Fuel = Tone(0xF0894C), Red = Tone(0xFF9585), Dark = Tone(0x0B1216);

    private string typing, typed;
    private GUIStyle field;
    string ITypingWindow.TypingField => typing;

    private static string T(string key, params NamedArgument[] values) => ("RFE_Wagon" + key).Translate(values);

    private static void Box(Rect rect, Color fill, Color? line = null, float radius = 3, float width = 1)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (line is { } color)
        {
            Fill(rect, color, radius);
            rect = rect.ContractedBy(width);
            radius -= width;
        }
        Fill(rect, fill, radius);
    }

    // The game draws only square boxes, so the corners are quarters of a disc.
    private static void Fill(Rect rect, Color color, float radius)
    {
        radius = Mathf.Min(radius, rect.width / 2, rect.height / 2);
        if (radius < 1)
        {
            Widgets.DrawBoxSolid(rect, color);
            return;
        }
        var disc = WagonTextures.Disc(Mathf.Max(1, Mathf.RoundToInt(radius * Prefs.UIScale)));
        GUI.color = color;
        float side = rect.height - 2 * radius, middle = rect.width - 2 * radius;
        if (middle > 0) GUI.DrawTexture(new Rect(rect.x + radius, rect.y, middle, rect.height), BaseContent.WhiteTex);
        if (side > 0)
        {
            GUI.DrawTexture(new Rect(rect.x, rect.y + radius, radius, side), BaseContent.WhiteTex);
            GUI.DrawTexture(new Rect(rect.xMax - radius, rect.y + radius, radius, side), BaseContent.WhiteTex);
        }
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 == 1, low = i > 1;
            GUI.DrawTextureWithTexCoords(new Rect(right ? rect.xMax - radius : rect.x, low ? rect.yMax - radius : rect.y, radius, radius),
                disc, new Rect(right ? .5f : 0, low ? 0 : .5f, .5f, .5f));
        }
        GUI.color = Color.white;
    }

    /// <summary>A text that always fits. Long translations use a smaller font, then more lines, then end with dots.</summary>
    private static void Label(Rect rect, string text, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, GameFont font = GameFont.Small)
    {
        if (Event.current.type != EventType.Repaint || text.NullOrEmpty()) return;
        Text.Anchor = anchor;
        Text.WordWrap = false;
        GUI.color = color;
        Text.Font = font;
        float width = Text.CalcSize(text).x;
        while (width > rect.width && Text.Font > GameFont.Tiny)
        {
            Text.Font--;
            width = Text.CalcSize(text).x;
        }
        if (width > rect.width)
        {
            Text.WordWrap = true;
            if (Text.CalcHeight(text, rect.width) > rect.height + 1)
            {
                Text.WordWrap = false;
                TooltipHandler.TipRegion(rect, text);
                text = text.Truncate(rect.width);
            }
        }
        Widgets.Label(rect, text);
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        GUI.color = Color.white;
    }

    private static float Width(string text)
    {
        Text.Font = GameFont.Small;
        return Text.CalcSize(text).x;
    }

    private static Color Shade(WagonMood mood) => mood switch { WagonMood.Good => Mint, WagonMood.Warning => Amber, _ => Soft };

    private bool Press(Rect rect)
    {
        if (!Widgets.ButtonInvisible(rect)) return false;
        SoundDefOf.Click.PlayOneShotOnCamera();
        // Leave the text field, so that it shows the new value.
        typing = null;
        UI.UnfocusCurrentControl();
        return true;
    }

    private bool Button(Rect rect, string label, bool enabled = true, bool main = false, string tip = null, bool chosen = false)
    {
        bool hot = enabled && Mouse.IsOver(rect);
        if (main && enabled) Box(rect, hot ? Tone(0xFFCF86) : Amber);
        else Box(rect, chosen ? Tone(0x1F5A50) : hot ? KeyHot : enabled ? Key : Pane, chosen ? Mint : enabled ? Edge : Line);
        Label(new Rect(rect.x + 5, rect.y, rect.width - 10, rect.height), label, !enabled ? Tone(0x7D919B) : main ? Tone(0x221604) : Paper, TextAnchor.MiddleCenter);
        if (tip != null) TooltipHandler.TipRegion(rect, tip);
        return enabled && Press(rect);
    }

    private bool Arrow(Rect rect, bool up, bool enabled)
    {
        bool hot = enabled && Mouse.IsOver(rect);
        Box(rect, hot ? KeyHot : enabled ? Key : Pane, enabled ? Edge : Line);
        var c = rect.center;
        float d = up ? 3 : -3;
        var color = enabled ? Paper : Edge;
        Widgets.DrawLine(new Vector2(c.x - 6, c.y + d), new Vector2(c.x, c.y - d), color, 2);
        Widgets.DrawLine(new Vector2(c.x, c.y - d), new Vector2(c.x + 6, c.y + d), color, 2);
        return enabled && Press(rect);
    }

    private static void Cross(Vector2 c, float r, Color color)
    {
        Widgets.DrawLine(new Vector2(c.x - r, c.y - r), new Vector2(c.x + r, c.y + r), color, 1.6f);
        Widgets.DrawLine(new Vector2(c.x - r, c.y + r), new Vector2(c.x + r, c.y - r), color, 1.6f);
    }

    private static void Pill(Rect rect, bool on, bool enabled)
    {
        Box(rect, !enabled ? Pane : on ? Tone(0x1F7A69) : Tone(0x41545E), !enabled ? Line : on ? Mint : Tone(0x6A808B), rect.height / 2);
        float r = rect.height - 8;
        Box(new Rect(on ? rect.xMax - r - 4 : rect.x + 4, rect.y + 4, r, r), !enabled ? Edge : on ? Tone(0xEAFFF9) : Tone(0xC8D5DA), null, r / 2);
    }

    /// <summary>A line of the settings with a switch at its end.</summary>
    /// <param name="need">Why the switch does not work yet.</param>
    private bool Switch(string label, bool on, string tip = null, string need = null)
    {
        var row = Next(need == null ? 32 : 46);
        bool enabled = need == null;
        if (enabled && Mouse.IsOver(row)) Box(row.ExpandedBy(6, 0), new Color(1, 1, 1, .035f));
        Label(new Rect(row.x, row.y, row.width - 58, enabled ? row.height : 26), label, enabled ? Paper : Soft);
        if (!enabled) Label(new Rect(row.x, row.y + 24, row.width - 58, 20), need, Soft, font: GameFont.Tiny);
        Pill(new Rect(row.xMax - 46, row.center.y - 12, 46, 24), on && enabled, enabled);
        if (tip != null) TooltipHandler.TipRegion(row, tip);
        return enabled && Press(row);
    }

    private static void Bar(Rect rect, float share, Color color)
    {
        Box(rect, Dark, null, 2);
        if (share > 0) Box(new Rect(rect.x, rect.y, Mathf.Max(3, Mathf.Round(rect.width * Mathf.Clamp01(share))), rect.height), share < .15f ? Tone(0xFF7A66) : color, null, 2);
    }

    /// <summary>A number with a button on each side.</summary>
    /// <returns>The new number, or the old one.</returns>
    private int Number(string id, Rect rect, int value, int min, int max)
    {
        const float key = 30;
        int step = GenUI.CurrentAdjustmentMultiplier(), next = value;
        if (Button(new Rect(rect.x, rect.y, key, rect.height), "−", value > min)) next = value - step;
        if (Button(new Rect(rect.xMax - key, rect.y, key, rect.height), "+", value < max)) next = value + step;
        var box = new Rect(rect.x + key + 3, rect.y, rect.width - 2 * key - 6, rect.height);
        bool focused = GUI.GetNameOfFocusedControl() == id;
        Box(box, Dark, focused ? Amber : Edge);
        if (focused)
        {
            if (typing != id)
            {
                (typing, typed) = (id, value.ToString());
                // Typing replaces the old number.
                (GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor)?.SelectAll();
            }
        }
        else if (typing == id) typing = null;
        string shown = typing == id ? typed : value.ToString();
        string text = Entry(id, box, shown, 6, TextAnchor.MiddleCenter);
        if (typing == id && text != shown)
        {
            typed = new string(text.Where(char.IsAsciiDigit).ToArray());
            if (int.TryParse(typed, out int number)) next = number;
        }
        return Mathf.Clamp(next, min, max);
    }

    private string Entry(string id, Rect rect, string text, int limit, TextAnchor anchor)
    {
        if (field == null)
        {
            Text.Font = GameFont.Small;
            field = new GUIStyle(Text.CurFontStyle) { wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(4, 4, 0, 0) };
            foreach (var state in new[] { field.normal, field.hover, field.focused, field.active }) state.textColor = Color.white;
        }
        field.alignment = anchor;
        GUI.SetNextControlName(id);
        GUI.color = Paper;
        string result = GUI.TextField(rect, text, limit, field);
        GUI.color = Color.white;
        return result;
    }

    // The right pane is a column. Every line asks for its height.
    private float column, line;
    private Rect Next(float height, float gap = 8)
    {
        var rect = new Rect(0, line, column, height);
        line += height + gap;
        return rect;
    }

    private void Note(string text, Color? color = null)
    {
        Text.Font = GameFont.Small;
        Text.WordWrap = true;
        var rect = Next(Text.CalcHeight(text, column));
        GUI.color = color ?? Soft;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
    }

    private void Header(string text, string value = null, Color? color = null)
    {
        var row = Next(22, 6);
        float right = value == null ? 0 : Mathf.Min(Width(value) + 2, row.width * .62f);
        Label(new Rect(row.x, row.y, row.width - right - 8, row.height), text, Soft);
        if (value != null) Label(new Rect(row.xMax - right, row.y, right, row.height), value, color ?? Soft, TextAnchor.MiddleRight);
    }

    private void Pair(string text, string value, Color? color = null)
    {
        var row = Next(30, 0);
        float right = Mathf.Min(Width(value) + 2, row.width * .55f);
        Label(new Rect(row.x, row.y, row.width - right - 8, row.height), text, Paper);
        Label(new Rect(row.xMax - right, row.y, right, row.height), value, color ?? Paper, TextAnchor.MiddleRight);
        Widgets.DrawBoxSolid(new Rect(row.x, row.yMax - 1, row.width, 1), Tone(0x34464F));
    }

    private int NumberRow(string text, string id, int value, int min, int max, float indent = 0)
    {
        var row = Next(32, 6);
        Label(new Rect(row.x + indent, row.y, row.width - 146 - 2 * indent, row.height), text, Paper);
        return Number(id, new Rect(row.xMax - 138 - indent, row.y, 138, row.height), value, min, max);
    }
}
