using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.AutoMachineTool;

/// <summary>
/// A small window above the command bar that changes the selected machines at once. It holds a row of tiles
/// with pictures, the settings of the chosen tile and one line that says what the machine does now.
/// </summary>
internal abstract class DevicePanel : Window
{
    private static Color Tone(int value) => new((value >> 16) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f);
    protected static readonly Color Paper = Tone(0xF0F5F7), Muted = Tone(0xB3C9D6), Mint = Tone(0x73E8CA),
        Gold = Tone(0xFFCD68), Red = Tone(0xF5786E), Green = Tone(0x78E18E);
    private static readonly Color Line = Tone(0x4C6474), Panel = Tone(0x19262F), Deep = Tone(0x101B23),
        Header = Tone(0x243642), Slate = Tone(0x22313C), Chosen = Tone(0x1F4A43), Hover = Tone(0x395264),
        Button = Tone(0x2C4150), Faded = Tone(0x8FA5B2);
    protected const float Side = 14f, RowHeight = 34f;
    private const float PanelWidth = 474f, Border = 2f, HeaderHeight = 40f, TileHeight = 98f, BodyHeight = 88f;

    private readonly Building[] devices;
    private readonly Map map;
    private readonly int selected;
    private readonly Rect anchor;
    private string typing, typed;
    private GUIStyle largeField, smallField;

    protected DevicePanel(IEnumerable<Building> machines, Rect command)
    {
        devices = machines.ToArray();
        map = devices[0].Map;
        selected = Find.Selector.SelectedObjects.Count;
        anchor = command;
        doWindowBackground = drawShadow = preventCameraMotion = closeOnAccept = false;
        soundAppear = null;
    }

    protected override float Margin => 0f;
    protected virtual float FooterHeight => 0f;

    private bool IsCurrent => map == Find.CurrentMap && WorldRendererUtility.DrawingMap &&
        selected == Find.Selector.SelectedObjects.Count &&
        devices.All(d => d.Spawned && d.Faction == Faction.OfPlayer && d.Map == map && Find.Selector.IsSelected(d));

    protected override void SetInitialSizeAndPosition()
    {
        float width = PanelWidth + 2 * Border;
        float height = HeaderHeight + 12 + TileHeight + BodyHeight + RowHeight + FooterHeight + 2 * Border;
        windowRect = new Rect(
            Mathf.Clamp(anchor.center.x - width * .52f, 4, Mathf.Max(4, UI.screenWidth - width - 4)),
            Mathf.Clamp(anchor.y - height - 8, 4, Mathf.Max(4, UI.screenHeight - height - 4)), width, height);
    }

    public override void Notify_ResolutionChanged() => SetInitialSizeAndPosition();

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!IsCurrent) Close(false);
    }

    public override void PostClose()
    {
        if (typing != null) UI.UnfocusCurrentControl();
        base.PostClose();
    }

    // The game reads its hotkeys before it draws the windows. A digit would also change the speed of time.
    [HarmonyPatch(typeof(WindowStack), nameof(WindowStack.HandleEventsHighPriority))]
    private static class TypingKeys
    {
        private static void Prefix(WindowStack __instance)
        {
            var ev = Event.current;
            if (ev.type != EventType.KeyDown || __instance.WindowOfType<DevicePanel>() is not { typing: { } field } panel ||
                GUI.GetNameOfFocusedControl() != field || !__instance.GetsInput(panel)) return;
            switch (ev.keyCode)
            {
                case KeyCode.None or KeyCode.Escape or KeyCode.Backspace or KeyCode.Delete or
                    KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.Home or KeyCode.End:
                    return;
                case KeyCode.Return or KeyCode.KeypadEnter:
                    UI.UnfocusCurrentControl();
                    ev.Use();
                    return;
            }
            // The character usually comes in an event of its own.
            if (ev.character == '\0') ev.Use();
            else ev.keyCode = KeyCode.None;
        }
    }

    protected abstract string Title { get; }
    /// <summary>Draws from the right edge to the left. Returns nothing, because the title has the rest.</summary>
    protected virtual void DrawSwitches(Rect rect) { }
    protected abstract void DrawTiles(Rect rect);
    protected abstract void DrawBody(Rect rect);
    protected abstract (string Text, Color Dot, bool Warning) Status { get; }
    protected virtual void DrawFooter(Rect rect) { }

    public override void DoWindowContents(Rect inRect)
    {
        // The selection can change between WindowUpdate and this event.
        if (!IsCurrent) return;
        var (font, alignment, wrap, color) = (Text.Font, Text.Anchor, Text.WordWrap, GUI.color);
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            GUI.color = Color.white;
            Widgets.DrawBoxSolid(inRect, Deep);
            var r = inRect.ContractedBy(Border);
            Widgets.DrawBoxSolidWithOutline(r, Panel, Line);
            var head = new Rect(r.x, r.y, r.width, HeaderHeight);
            Widgets.DrawBoxSolidWithOutline(head, Header, Line);
            if (Key(new Rect(head.xMax - 36, head.y + 6, 28, 28), "×")) Close();
            Label(new Rect(head.x + Side, head.y, head.width - 60, head.height),
                Title + (devices.Length > 1 ? " ×" + devices.Length : ""), Paper);
            DrawSwitches(new Rect(head.x + Side, head.y + 6, head.width - Side - 45, 28));

            var tiles = new Rect(r.x + Side, head.yMax + 12, r.width - 2 * Side, TileHeight);
            DrawTiles(tiles);
            DrawBody(new Rect(tiles.x, tiles.yMax + 12, tiles.width, BodyHeight - 12));

            var bar = new Rect(r.x + 1, tiles.yMax + BodyHeight, r.width - 2, RowHeight);
            Widgets.DrawBoxSolid(bar, Deep);
            var (text, dot, warning) = Status;
            GUI.DrawTexture(new Rect(tiles.x, bar.center.y - 4.5f, 9, 9), BaseContent.WhiteTex,
                ScaleMode.StretchToFill, true, 0, dot, 0, 4.5f);
            Label(new Rect(tiles.x + 18, bar.y, tiles.width - 18, bar.height), text, warning ? Gold : Paper);
            if (FooterHeight > 0) DrawFooter(new Rect(tiles.x, bar.yMax, tiles.width, FooterHeight));
        }
        finally
        {
            (Text.Font, Text.Anchor, Text.WordWrap, GUI.color) = (font, alignment, wrap, color);
        }
    }

    /// <summary>A line of text. Long translations use the tiny font, then a second line.</summary>
    protected static void Label(Rect rect, string text, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        Text.Anchor = alignment;
        GUI.color = color;
        if (Text.CalcSize(text).x > rect.width)
        {
            Text.Font = GameFont.Tiny;
            Text.WordWrap = Text.CalcSize(text).x > rect.width;
        }
        Widgets.Label(rect, text);
        Text.WordWrap = false;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
    }

    protected static void Note(Rect rect, string text)
    {
        Text.WordWrap = true;
        GUI.color = Muted;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
        Text.WordWrap = false;
    }

    private bool Press(Rect rect)
    {
        if (!Widgets.ButtonInvisible(rect)) return false;
        SoundDefOf.Click.PlayOneShotOnCamera();
        // Leave the number field, so that it shows the new value.
        typing = null;
        UI.UnfocusCurrentControl();
        return true;
    }

    private bool Key(Rect rect, string label)
    {
        bool hot = Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(rect, hot ? Hover : Button, hot ? Paper : Line);
        Label(rect, label, Paper, TextAnchor.MiddleCenter);
        return Press(rect);
    }

    /// <param name="badge">How many of the selected machines do this job, when they do different ones.</param>
    protected bool Tile(Rect row, int index, Texture2D picture, string name, bool chosen, int badge, string tip = null)
    {
        float width = (row.width - 12) / 3;
        var rect = new Rect(row.x + index * (width + 6), row.y, width, row.height);
        bool hot = Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(rect, chosen ? Chosen : hot ? Hover : Slate, chosen ? Mint : hot ? Paper : Line, chosen ? 2 : 1);
        GUI.DrawTexture(new Rect(rect.center.x - 62, rect.y + 8, 124, 54), picture);
        Label(new Rect(rect.x + 4, rect.yMax - 34, rect.width - 8, 30), name, chosen ? Mint : Paper, TextAnchor.MiddleCenter);
        if (badge > 0) Label(new Rect(rect.xMax - 45, rect.y + 2, 40, 22), "×" + badge, Gold, TextAnchor.MiddleRight);
        if (tip != null) TooltipHandler.TipRegion(rect, tip);
        return Press(rect);
    }

    /// <summary>A switch with an icon, aligned to the right. The rest of the row stays in <paramref name="row"/>.</summary>
    protected bool Switch(ref Rect row, Texture2D icon, string label, bool chosen, Color light, Color fill)
    {
        float width = Text.CalcSize(label).x + 44;
        var rect = new Rect(row.xMax - width, row.y, width, row.height);
        row.width -= width + 3;
        bool hot = Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(rect, chosen ? fill : hot ? Hover : Panel, chosen ? light : hot ? Paper : Line);
        GUI.color = new Color(1, 1, 1, chosen || hot ? 1 : .45f);
        GUI.DrawTexture(new Rect(rect.x + 7, rect.y + 4, 20, 20), icon);
        GUI.color = Color.white;
        Label(new Rect(rect.x + 33, rect.y, width - 33, rect.height), label, chosen ? light : hot ? Paper : Faded);
        return Press(rect);
    }

    /// <summary>A number with a button on each side. Null means that the machines have different numbers.</summary>
    /// <returns>The new number, or null if it did not change.</returns>
    private int? Number(string id, Rect rect, int? value, bool small)
    {
        float key = small ? 28 : 36;
        int step = GenUI.CurrentAdjustmentMultiplier();
        int? next = null;
        if (Key(new Rect(rect.x, rect.y, key, rect.height), "−")) next = (value ?? 0) - step;
        if (Key(new Rect(rect.xMax - key, rect.y, key, rect.height), "+")) next = (value ?? 0) + step;

        var field = new Rect(rect.x + key, rect.y, rect.width - 2 * key, rect.height);
        var color = value == null ? Gold : Mint;
        Widgets.DrawBoxSolidWithOutline(field, Deep, color);
        if (GUI.GetNameOfFocusedControl() == id)
        {
            if (typing != id)
            {
                (typing, typed) = (id, value?.ToString() ?? "");
                // Typing replaces the old number.
                (GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor)?.SelectAll();
            }
        }
        else if (typing == id) typing = null;
        var shown = typing == id ? typed : value?.ToString() ?? "…";
        GUI.SetNextControlName(id);
        GUI.color = color;
        var text = GUI.TextField(field, shown, 4, small ? smallField ??= Style(GameFont.Small) : largeField ??= Style(GameFont.Medium));
        GUI.color = Color.white;
        if (typing != id || text == shown) return next;
        typed = new string(text.Where(char.IsAsciiDigit).ToArray());
        return int.TryParse(typed, out int number) ? number : next;

        static GUIStyle Style(GameFont font)
        {
            var before = Text.Font;
            Text.Font = font;
            var style = new GUIStyle(Text.CurFontStyle)
            {
                alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip,
                padding = new RectOffset(2, 2, 0, 0)
            };
            Text.Font = before;
            foreach (var state in new[] { style.normal, style.hover, style.focused, style.active }) state.textColor = Color.white;
            return style;
        }
    }

    /// <summary>A sentence with a number in it, at the place that the translation chose.</summary>
    /// <param name="click">What a click on the words does, if the sentence belongs to a check box.</param>
    /// <returns>The new number, or null if it did not change.</returns>
    protected int? Sentence(string id, Rect rect, string text, int? value, bool small = false, Action click = null)
    {
        int at = text.IndexOf("{0}", StringComparison.Ordinal);
        string before = at < 0 ? text : text[..at].TrimEnd(), after = at < 0 ? "" : text[(at + 3)..].TrimStart();
        const float gap = 8;
        float box = small ? 102 : 134, room = rect.width - box - 2 * gap;
        float left = Text.CalcSize(before).x, right = Text.CalcSize(after).x;
        if (left + right > room)
        {
            // Label chooses the font for each part by its width.
            float scale = room / (left + right);
            left *= scale;
            right *= scale;
        }
        float x = rect.x;
        if (before != "")
        {
            Words(new Rect(x, rect.y, left + 1, rect.height), before);
            x += left + gap;
        }
        float height = small ? 28 : RowHeight;
        var next = Number(id, new Rect(x, rect.y + (rect.height - height) / 2, box, height), value, small);
        if (after != "") Words(new Rect(x + box + gap, rect.y, right + 1, rect.height), after);
        return next;

        void Words(Rect place, string part)
        {
            Label(place, part, Paper);
            if (click != null && Press(place)) click();
        }
    }

    protected static float ChipsWidth(int[] values)
    {
        float width = -5;
        foreach (int value in values) width += ChipWidth(value) + 5;
        return width;
    }

    private static float ChipWidth(int value) => Text.CalcSize(value.ToStringCached()).x + 22;

    /// <returns>The chosen number, or null.</returns>
    protected int? Chips(float x, float y, int[] values)
    {
        int? chosen = null;
        foreach (int value in values)
        {
            var rect = new Rect(x, y, ChipWidth(value), 28);
            x = rect.xMax + 5;
            bool hot = Mouse.IsOver(rect);
            Widgets.DrawBoxSolidWithOutline(rect, hot ? Hover : Slate, hot ? Paper : Line);
            Label(rect, value.ToStringCached(), hot ? Paper : Muted, TextAnchor.MiddleCenter);
            if (Press(rect)) chosen = value;
        }
        return chosen;
    }

    protected static float CheckWidth(string label) => Text.CalcSize(label).x + 26;

    /// <param name="on">Null when the machines differ. A click then turns the option on for all of them.</param>
    protected bool Check(Rect rect, string label, bool? on)
    {
        var box = new Rect(rect.x, rect.center.y - 9, 18, 18);
        bool hot = Mouse.IsOver(rect);
        Widgets.DrawBoxSolidWithOutline(box, on == true ? Mint : Deep, on == true ? Mint : hot ? Paper : Faded);
        if (on == true)
        {
            Widgets.DrawLine(new Vector2(box.x + 4, box.y + 9), new Vector2(box.x + 8, box.y + 13), Deep, 2.4f);
            Widgets.DrawLine(new Vector2(box.x + 7.5f, box.y + 13), new Vector2(box.x + 14.5f, box.y + 5), Deep, 2.4f);
        }
        else if (on == null) Widgets.DrawBoxSolid(new Rect(box.x + 4, box.y + 7, 10, 4), Gold);
        Label(new Rect(rect.x + 25, rect.y, rect.width - 25, rect.height), label, Paper);
        return Press(rect);
    }

    /// <summary>The common value of a setting, or null when the machines differ.</summary>
    protected static T? Common<TMachine, T>(IReadOnlyList<TMachine> machines, Func<TMachine, T> read) where T : struct
    {
        var first = read(machines[0]);
        for (int i = 1; i < machines.Count; i++)
            if (!EqualityComparer<T>.Default.Equals(first, read(machines[i]))) return null;
        return first;
    }
}
