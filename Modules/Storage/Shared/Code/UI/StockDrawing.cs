using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI;

internal static class StockDrawing
{
    internal static readonly Color Slot = new Color32(51, 60, 68, 255);
    internal static readonly Color Border = new Color32(80, 95, 105, 255);
    internal static readonly Color Hover = new Color32(72, 89, 101, 255);
    internal static readonly Color Selected = new Color32(60, 89, 108, 255);
    internal static readonly Color Well = new Color32(27, 36, 43, 255);
    internal static readonly Color Blue = new Color32(168, 220, 245, 255);
    internal static readonly Color Soft = new Color32(203, 212, 220, 255);
    internal static readonly Color Gold = new Color32(246, 196, 117, 255);
    internal static readonly Color Red = new Color32(255, 162, 139, 255);
    internal static bool Paint => Event.current.type == EventType.Repaint;

    internal static void Label(Rect rect, string text, Color color, GameFont font = GameFont.Tiny,
        TextAnchor anchor = TextAnchor.MiddleCenter, bool fit = false)
    {
        if (!Paint) return;
        Text.Font = font;
        Text.Anchor = anchor;
        GUI.color = color;
        if (fit) Widgets.LabelEllipses(rect, text);
        else Widgets.Label(rect, text);
        GUI.color = Color.white;
    }

    internal static void Left(Rect rect, string text, Color color, GameFont font = GameFont.Small) =>
        Label(rect, text, color, font, TextAnchor.MiddleLeft, true);

    internal static bool Button(Rect rect, string text, bool selected = false, bool enabled = true, string tip = null)
    {
        if (Paint)
        {
            Widgets.DrawBoxSolidWithOutline(rect, enabled && Mouse.IsOver(rect) ? Hover : selected ? Selected : Slot,
                selected ? Blue : Border);
            Label(rect.ContractedBy(2), text, !enabled ? Color.gray : selected ? Blue : Color.white, fit: true);
        }
        if (tip != null && Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, tip);
        return enabled && Widgets.ButtonInvisible(rect);
    }

    internal static bool Icon(Rect rect, Texture2D icon, string tip, Color? color = null)
    {
        if (Paint)
        {
            GUI.color = Mouse.IsOver(rect) ? Color.white : color ?? Soft;
            GUI.DrawTexture(rect.ContractedBy(4), icon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, tip);
        return Widgets.ButtonInvisible(rect);
    }

    internal static void Layers(float x, float y)
    {
        if (!Paint) return;
        for (int k = 0; k < 3; k++)
        {
            float top = y + k * 3f;
            Widgets.DrawLine(new Vector2(x, top), new Vector2(x + 6, top + 3), Blue, 1.4f);
            Widgets.DrawLine(new Vector2(x + 6, top + 3), new Vector2(x + 12, top), Blue, 1.4f);
        }
        Widgets.DrawLine(new Vector2(x, y), new Vector2(x + 6, y - 3), Blue, 1.4f);
        Widgets.DrawLine(new Vector2(x + 6, y - 3), new Vector2(x + 12, y), Blue, 1.4f);
    }

    internal static void Star(Vector2 center, Color color, float radius)
    {
        if (!Paint) return;
        var from = center + new Vector2(0, -radius);
        for (int i = 1; i <= 5; i++)
        {
            float angle = i * Mathf.PI * .8f;
            var to = center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
            Widgets.DrawLine(from, to, color, 1.75f);
            from = to;
        }
    }

    internal static bool StarButton(Rect rect, bool set, string tip)
    {
        bool pressed = Button(rect, "", set, tip: tip);
        Star(rect.center, set ? Gold : Soft, 9);
        return pressed;
    }

    internal static void Lock(float x, float y)
    {
        Widgets.DrawBoxSolidWithOutline(new Rect(x + 2, y, 6, 7), Well, Red);
        Widgets.DrawBoxSolidWithOutline(new Rect(x, y + 4, 10, 8), Well, Red);
        Widgets.DrawBoxSolid(new Rect(x + 4, y + 7, 2, 3), Red);
    }

    internal static void Item(Rect rect, Thing thing)
    {
        if (!Paint || thing.Destroyed) return;
        Widgets.ThingIcon(rect, thing);
        GUI.color = Color.white;
    }
}
