using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI;

internal sealed class Dialog_StorageAppearance : Window
{
    // The clipboard holds a snapshot, never the building or its storage filters.
    private static StorageAppearance clipboard;
    private readonly StorageAppearance style;
    private readonly bool fridge;
    private int slot = -1;

    internal Dialog_StorageAppearance(CompStorageDisplay display)
    {
        style = display.Appearance;
        fridge = style.Kind == StorageDisplayKind.Refrigerated;
        draggable = true;
        forcePause = true;
        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
    }

    public override Vector2 InitialSize => new(550, fridge ? 497 : 373);

    protected override void SetInitialSizeAndPosition()
    {
        base.SetInitialSizeAndPosition();
        windowRect.x = Mathf.Max(0, Verse.UI.screenWidth - windowRect.width - 24);
    }

    private static bool Swatch(Rect rect, int rgb, bool selected, string tooltip)
    {
        Widgets.DrawBoxSolid(rect, StorageDisplay.Unpack(rgb));
        if (selected || Mouse.IsOver(rect))
        {
            Color old = GUI.color;
            GUI.color = Color.black;
            Widgets.DrawBox(rect, 3);
            GUI.color = Color.white;
            Widgets.DrawBox(rect, selected ? 2 : 1);
            GUI.color = old;
        }
        TooltipHandler.TipRegion(rect, tooltip);
        return Widgets.ButtonInvisible(rect);
    }

    private void DrawSlots()
    {
        if (style.Colors.Length == 1)
        {
            Widgets.Label(new Rect(0, 49, 150, 32), "RFE_DisplayPixels".Translate());
            Widgets.DrawBoxSolid(new Rect(1, 87, 137, 144), new Color(.09f, .12f, .14f));
            var pixel = StorageDisplay.Unpack(style.Colors[0]);
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 8; x++)
                    Widgets.DrawBoxSolid(new Rect(11 + 15*x, 93 + 15*y, 12, 12), pixel);
            return;
        }
        if (Widgets.ButtonText(new Rect(0, 47, 140, 33), "RFE_DisplayAll".Translate())) slot = -1;
        if (slot == -1) Widgets.DrawBox(new Rect(0, 47, 140, 33), 2);
        int columns = fridge ? 2 : 1;
        for (int i = 0; i < style.Colors.Length; i++)
        {
            var rect = new Rect(1 + i%columns*71, 90 + i/columns*37, fridge ? 66 : 138, 31);
            var name = (fridge ? "RFE_DisplayBrick" : "RFE_DisplayCassette").Translate(i+1);
            if (Swatch(rect, style.Colors[i], slot == i, name)) slot = i;
        }
    }

    private void DrawPalette(float width)
    {
        int rgb = style.Colors[Mathf.Max(0, slot)];
        bool mixed = slot == -1 && !style.HasUniformColor(rgb);
        float left = 165, span = width - left;
        var caption = mixed ? "RFE_DisplayMixed".Translate().ToString() : $"#{rgb:X6}";
        Widgets.Label(new Rect(left, 51, span, 28), caption);
        float step = span / StorageAppearance.Palette.Length;
        for (int i = 0; i < StorageAppearance.Palette.Length; i++)
        {
            int color = StorageAppearance.Palette[i].Rgb;
            var cell = new Rect(left + step*i, 88, step-4, 32);
            if (Swatch(cell, color, !mixed && rgb == color, $"#{color:X6}"))
            {
                style.SetColor(slot, color);
                return;
            }
        }
        for (int channel = 0; channel < 3; channel++)
        {
            int shift = (2-channel)*8;
            int value = rgb >> shift & 255;
            float y = 135 + channel*34;
            Widgets.Label(new Rect(left, y, 26, 27), "RGB"[channel].ToString());
            int changed = Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(left+28, y, span-78, 26),
                value, 0, 255, true, null, null, null, 1));
            Widgets.Label(new Rect(width-37, y, 37, 28), changed.ToString());
            if (changed != value)
            {
                rgb = (rgb & ~(255 << shift)) | (changed << shift);
                style.SetColor(slot, rgb);
            }
        }
    }

    private static void Effect(float y, float width, string key, ref bool enabled, ref int amount)
    {
        Widgets.CheckboxLabeled(new Rect(0, y, 194, 28), key.Translate(), ref enabled);
        if (enabled)
            amount = Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(212, y, width-275, 28),
                amount, 1, 100, true, null, null, null, 1));
        Widgets.Label(new Rect(width-53, y, 53, 28), amount + "%");
    }

    internal void Copy() => clipboard = style.Snapshot();
    internal bool Paste() => style.CopyFrom(clipboard);

    public override void DoWindowContents(Rect inRect)
    {
        float width = inRect.width;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, width-28, 40), "RFE_DisplayTitle".Translate());
        Text.Font = GameFont.Small;
        DrawSlots();
        DrawPalette(width);
        if (fridge)
        {
            Effect(253, width, "RFE_DisplayFrost", ref style.Frost, ref style.Density);
            Effect(291, width, "RFE_DisplayIcicles", ref style.Icicles, ref style.Length);
            Effect(329, width, "RFE_DisplayLight", ref style.Light, ref style.Brightness);
        }

        float y = inRect.height-43;
        float step = (width+6)/4;
        if (Widgets.ButtonText(new Rect(0, y, step-6, 40), "RFE_DisplayCopy".Translate()))
        {
            Copy();
            Messages.Message("RFE_DisplayCopied".Translate(), MessageTypeDefOf.SilentInput, false);
        }
        Rect paste = new(step, y, step-6, 40);
        bool compatible = clipboard?.Kind == style.Kind;
        TooltipHandler.TipRegion(paste, "RFE_DisplayPasteTip".Translate());
        if (Widgets.ButtonText(paste, "RFE_DisplayPaste".Translate(), active: compatible) && compatible) Paste();
        if (Widgets.ButtonText(new Rect(step*2, y, step-6, 40), "RFE_DisplayReset".Translate()))
            style.CopyFrom(new StorageAppearance(style.Kind));
        if (Widgets.ButtonText(new Rect(step*3, y, step-6, 40), "CloseButton".Translate())) Close();
    }
}
