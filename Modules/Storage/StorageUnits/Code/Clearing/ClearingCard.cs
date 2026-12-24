using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.Storage;

/// <summary>
/// The choice for a storage unit that still holds something. The size covers the longest state,
/// so that nothing moves when the numbers, the state or the place of the mouse change.
/// </summary>
[StaticConstructorOnStartup]
internal sealed class ClearingCard : Window
{
    private const float Pad = 12, Gap = 6, Inner = 8, Mark = 12, CloseDelay = .35f;

    internal readonly StorageClearing Clearing;
    private readonly bool packing;
    private readonly ClearingPreview preview;
    private bool pinned, asking, showArea;
    private float lastOver;

    // Where the buttons are, for the interface tests.
    internal readonly List<Rect> Options = [];
    internal bool Ready => preview.Ready;
    internal bool ShowsArea => showArea;

    // Heights in the current language, from the top.
    private float width, title, status, plain, unload, lineHeight, smallHeight, height;

    internal static ClearingCard Current => Find.WindowStack?.WindowOfType<ClearingCard>();

    private ClearingCard(StorageClearing clearing, bool pin)
    {
        Clearing = clearing;
        packing = clearing.Packing;
        preview = new ClearingPreview(clearing);
        layer = WindowLayer.GameUI;
        soundAppear = null;
        soundClose = null;
        focusWhenOpened = false;
        preventCameraMotion = false;
        closeOnAccept = false;
        drawShadow = false;
        lastOver = Time.realtimeSinceStartup;
        Pin(pin);
        Measure();
    }

    protected override float Margin => 0;
    public override Vector2 InitialSize => new(width, height);

    internal static void Show(StorageClearing clearing, bool pin)
    {
        var card = Current;
        if (card != null && card.Clearing == clearing && card.packing == clearing.Packing)
        {
            card.lastOver = Time.realtimeSinceStartup;
            if (pin) card.Pin(true);
            return;
        }
        // A pinned card stays until the player closes it.
        if (card is { pinned: true } && !pin) return;
        card?.Close(false);
        Find.WindowStack.Add(new ClearingCard(clearing, pin));
    }

    private void Pin(bool pin) => pinned = closeOnCancel = closeOnClickedOutside = pin;

    private string Say(string key, params NamedArgument[] args) => ("RFE_Clearing_" + key).Translate(args);
    private string Order(string key, params NamedArgument[] args) => Say(packing ? key + "Pack" : key, args);

    private void Measure()
    {
        // The widest numbers that a storage can show.
        string n = ClearingText.Number(88888), few = ClearingText.Number(888);
        string[] labels = [Say("Wait"), Say("Unload"), Say("Destroy"), Order("Cancel"), Say("DestroyYes"), Say("Back"), Say("Stop"), Say("StopDestroy")];
        string[] notes = [Say("WaitDesc"), Say("UnloadDesc"), Say("DestroyDesc"), Say("CancelDesc"), Order("DestroyYesDesc"), Say("BackDesc"),
            Say("StopDesc"), Say("StopDestroyDesc"), Say("Radius", few), Say("Searching")];
        string[] marked = [Say("Roofed", n), Say("Outdoors", n)];
        string[] texts = [Order("Hold", n), Say("DestroyAsk", n), Say("Unloading"), Say("Destroying"), Say("Left", n)];
        var font = Text.Font;
        var wrap = Text.WordWrap;
        Text.WordWrap = false;
        Text.Font = GameFont.Small;
        lineHeight = Text.LineHeight;
        float widest = Mathf.Max(labels.Max(s => Text.CalcSize(s).x) + 2 * Inner + 22, texts.Max(s => Text.CalcSize(s).x));
        Text.Font = GameFont.Tiny;
        smallHeight = Text.LineHeight;
        widest = Mathf.Max(widest, notes.Max(s => Text.CalcSize(s).x) + 2 * Inner, marked.Max(s => Text.CalcSize(s).x) + 2 * Inner + Mark + 6);
        Text.WordWrap = true;
        width = Mathf.Clamp(widest + 2 * Pad + 4, 300, 420);
        float inside = width - 2 * Pad;
        noteHeight = notes.Max(s => Text.CalcHeight(s, inside - 2 * Inner));
        noRoomHeight = Text.CalcHeight(Say("NoRoom", n), inside - 2 * Inner);
        Text.Font = GameFont.Small;
        statusHeight = texts.Max(s => Text.CalcHeight(s, inside));
        Text.Font = font;
        Text.WordWrap = wrap;

        title = Pad;
        status = title + lineHeight + 2;
        plain = lineHeight + noteHeight + 8;
        unload = plain + noteHeight + 2 * smallHeight + noRoomHeight + 4;
        height = status + statusHeight + Gap + 3 * plain + unload + 3 * Gap + Pad;
    }

    private float noteHeight, noRoomHeight, statusHeight;

    protected override void SetInitialSizeAndPosition() => Follow();

    // Next to the building. The card moves only with the map.
    private void Follow()
    {
        var sign = MachineOverlay.Sign(Clearing.Building);
        float half = Mathf.Max(sign.width, Clearing.Building.OccupiedRect().Width * Find.CameraDriver.CellSizePixels) / 2;
        float x = sign.center.x + half + 10;
        if (x + width > Verse.UI.screenWidth - 4) x = sign.center.x - half - 10 - width;
        float y = sign.center.y - 40;
        windowRect = new Rect(Mathf.Clamp(x, 4, Verse.UI.screenWidth - width - 4),
            Mathf.Clamp(y, 4, Verse.UI.screenHeight - 39 - height), width, height).Rounded();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        var building = Clearing.Building;
        if (!building.Spawned || building.Map != Find.CurrentMap || WorldRendererUtility.WorldSelected ||
            !Clearing.Holds || Clearing.Packing != packing)
        {
            Close(false);
            return;
        }
        Follow();
        if (!pinned && OnTheWay()) lastOver = Time.realtimeSinceStartup;
        if (!pinned && Time.realtimeSinceStartup - lastOver > CloseDelay) Close(false);
    }

    // Between the sign and the card. The mouse has to cross this strip.
    private bool OnTheWay()
    {
        var sign = MachineOverlay.Sign(Clearing.Building);
        var mouse = Verse.UI.MousePositionOnUIInverted;
        return mouse.y >= sign.yMin - 4 && mouse.y <= sign.yMax + 24 &&
            mouse.x >= Mathf.Min(sign.xMin, windowRect.xMin) && mouse.x <= Mathf.Max(sign.xMax, windowRect.xMax);
    }

    /// <summary>The map calls this in the moment when it can draw.</summary>
    internal void MapUpdate()
    {
        if (Clearing.Mode != ClearingMode.Wait || !Clearing.Building.Spawned) return;
        preview.Update();
        if (showArea) preview.Draw();
    }

    public override void DoWindowContents(Rect inRect)
    {
        bool repaint = Event.current.type == EventType.Repaint;
        if (repaint)
        {
            showArea = false;
            Options.Clear();
            if (Mouse.IsOver(inRect)) lastOver = Time.realtimeSinceStartup;
        }
        var (font, anchor, wrap) = (Text.Font, Text.Anchor, Text.WordWrap);
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        var line = new Rect(Pad, title, inRect.width - 2 * Pad, lineHeight);
        GUI.color = ColoredText.TipSectionTitleColor;
        Text.WordWrap = false;
        Widgets.Label(line, Clearing.Storage.RenamableLabel.Truncate(line.width));
        Text.WordWrap = true;
        GUI.color = Color.white;
        var body = new Rect(Pad, status + statusHeight + Gap, line.width, inRect.height);
        string left = ClearingText.Number(Clearing.Left);
        if (Clearing.Mode != ClearingMode.Wait) Working(body, left);
        else if (asking) Ask(body, left);
        else Choose(body, left);
        (Text.Font, Text.Anchor, Text.WordWrap) = (font, anchor, wrap);
    }

    private void Status(string text) => Widgets.Label(new Rect(Pad, status, width - 2 * Pad, statusHeight), text);

    private void Choose(Rect body, string left)
    {
        Status(Order("Hold", left));
        float y = body.y;
        if (Option(ref y, plain, Say("Wait"), Say("WaitDesc"), chosen: true)) SoundDefOf.Click.PlayOneShotOnCamera();
        var area = new Rect(Pad, y, body.width, unload);
        if (Event.current.type == EventType.Repaint) showArea = Mouse.IsOver(area);
        bool start = Option(ref y, unload, Say("Unload"), Say("UnloadDesc"));
        Area(new Rect(area.x + Inner, area.y + plain - 2, area.width - 2 * Inner, unload - plain));
        if (start) Clearing.Choose(ClearingMode.Unload);
        if (Option(ref y, plain, Say("Destroy"), Say("DestroyDesc"))) asking = true;
        if (Option(ref y, plain, Order("Cancel"), Say("CancelDesc"))) CancelOrder();
    }

    private void Area(Rect rect)
    {
        Text.Font = GameFont.Tiny;
        GUI.color = Note;
        var line = new Rect(rect.x, rect.y, rect.width, noteHeight);
        var found = preview.Summary;
        Widgets.Label(line, preview.Ready ? Say("Radius", ClearingText.Number(found.Radius)) : Say("Searching"));
        line = new Rect(rect.x, line.yMax, rect.width, smallHeight);
        Square(ref line, ClearingPreview.Roofed, "Roofed", found.Roofed);
        Square(ref line, ClearingPreview.Outdoors, "Outdoors", found.Outdoors);
        if (preview.Ready && found.NoRoom > 0)
        {
            GUI.color = SignalArt.Attention;
            Widgets.Label(new Rect(rect.x, line.y, rect.width, noRoomHeight), Say("NoRoom", ClearingText.Number(found.NoRoom)));
        }
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
    }

    private void Square(ref Rect line, Color color, string key, int count)
    {
        Widgets.DrawBoxSolid(new Rect(line.x, line.y + (line.height - Mark) / 2, Mark, Mark), color);
        GUI.color = Note;
        Widgets.Label(new Rect(line.x + Mark + 6, line.y, line.width - Mark - 6, line.height),
            Say(key, preview.Ready ? ClearingText.Number(count) : "\u2026"));
        line.y += line.height;
    }

    private void Ask(Rect body, string left)
    {
        Status(Say("DestroyAsk", left));
        float y = body.y;
        if (Option(ref y, plain, Say("DestroyYes"), Order("DestroyYesDesc"), color: ColorLibrary.RedReadable))
        {
            asking = false;
            Clearing.Choose(ClearingMode.Destroy);
        }
        if (Option(ref y, plain, Say("Back"), Say("BackDesc"))) asking = false;
    }

    private void Working(Rect body, string left)
    {
        asking = false;
        bool unloading = Clearing.Mode == ClearingMode.Unload;
        Status(Say(unloading ? "Unloading" : "Destroying"));
        float y = body.y;
        var bar = new Rect(Pad, y, body.width, 18);
        Widgets.FillableBar(bar, Mathf.Clamp01(1 - (float)Clearing.Left / Mathf.Max(1, Clearing.Total)), Progress, BaseContent.BlackTex, false);
        y = bar.yMax + 4;
        Widgets.Label(new Rect(Pad, y, body.width, statusHeight), Say("Left", left));
        y += statusHeight + Gap;
        // Reserve the line, so that the button below keeps its place.
        if (unloading && Clearing.Blocked)
        {
            Text.Font = GameFont.Tiny;
            GUI.color = SignalArt.Attention;
            Widgets.Label(new Rect(Pad, y, body.width, noRoomHeight), Say("NoRoom", left));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }
        y += noRoomHeight + Gap;
        if (Option(ref y, plain, Say(unloading ? "Stop" : "StopDestroy"), Say(unloading ? "StopDesc" : "StopDestroyDesc")))
            Clearing.Choose(ClearingMode.Wait);
        if (Option(ref y, plain, Order("Cancel"), Say("CancelDesc"))) CancelOrder();
    }

    private void CancelOrder()
    {
        SoundDefOf.Designate_Cancel.PlayOneShotOnCamera();
        Clearing.CancelOrder();
        Close(false);
    }

    private static readonly Color Note = new(.74f, .74f, .74f);
    private static readonly Texture2D Progress = SolidColorMaterials.NewSolidColorTexture(new Color(.72f, .57f, .2f));

    private bool Option(ref float y, float optionHeight, string label, string note, bool chosen = false, Color? color = null)
    {
        var rect = new Rect(Pad, y, width - 2 * Pad, optionHeight);
        y += optionHeight + Gap;
        if (Event.current.type == EventType.Repaint) Options.Add(rect);
        Widgets.DrawOptionBackground(rect, chosen);
        GUI.color = color ?? Color.white;
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(rect.x + Inner, rect.y + 3, rect.width - 2 * Inner - (chosen ? 22 : 0), lineHeight), label);
        GUI.color = Color.white;
        if (chosen) GUI.DrawTexture(new Rect(rect.xMax - Inner - 18, rect.y + 5, 18, 18), Widgets.CheckboxOnTex);
        Text.Font = GameFont.Tiny;
        GUI.color = Note;
        Widgets.Label(new Rect(rect.x + Inner, rect.y + 3 + lineHeight, rect.width - 2 * Inner, noteHeight), note);
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        return Widgets.ButtonInvisible(rect);
    }
}
