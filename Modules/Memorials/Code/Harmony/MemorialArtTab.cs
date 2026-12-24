using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch]
internal static class MemorialArtTab
{
    private const float TextWidth = 376f;
    private const float ColumnWidth = TextWidth + 46f;
    private static Page page;
    private static Vector2 windowSize;

    private static Thing Selected => Find.Selector.SingleSelectedThing?.GetInnerIfMinified();

    // The shared tab also displays ordinary art. Resize only the current window,
    // leaving the tab's stored size and the original text renderer untouched.
    [HarmonyPatch(typeof(InspectTabBase), "TabRect", MethodType.Getter), HarmonyPostfix]
    private static void Resize(InspectTabBase __instance, ref Rect __result)
    {
        if (__instance is not ITab_Art || Selected?.Graphic is not Graphic_Memorial) return;
        __result.width = Math.Min(ColumnWidth + 272f, UI.screenWidth);
        __result.yMin = Math.Max(8f, __result.yMax - 304f);
        windowSize = __result.size;
    }

    [HarmonyPatch(typeof(ITab_Art), "FillTab"), HarmonyPrefix]
    private static bool Draw()
    {
        var item = Selected;
        if (item?.Graphic is not Graphic_Memorial graphic) return true;
        var oldColor = GUI.color;
        var oldFont = Text.Font;
        try
        {
            Text.Font = GameFont.Small;
            if (page?.Graphic != graphic)
                page = new Page(graphic, item.TryGetComp<CompArt>());

            page.Render(windowSize);
            return false;
        }
        finally
        {
            GUI.color = oldColor;
            Text.Font = oldFont;
        }
    }

    // Cache the layout and UI material, without holding a reference to a map or a thing.
    private sealed class Page
    {
        internal readonly Graphic_Memorial Graphic;
        private readonly string title, description, dedication;
        private readonly float bodyHeight, noteHeight;
        private Vector2 scroll;

        internal Page(Graphic_Memorial graphic, CompArt art)
        {
            Graphic = graphic;
            title = art.Title;
            var full = art.GenerateImageDescription().ToString();
            // Other collections may use several paragraphs without a memorial dedication.
            var design = SpecialSculpture.For(Selected);
            int split = design == null || design.CollectionId == MemorialProgress.Original
                ? full.LastIndexOf("\n\n", StringComparison.Ordinal) : -1;
            description = split < 0 ? full : full.Substring(0, split);
            dedication = split < 0 ? "" : full.Substring(split + 2);
            bodyHeight = Text.CalcHeight(description, TextWidth - 18f);
            noteHeight = Text.CalcHeight(dedication, TextWidth - 18f);
        }

        internal void Render(Vector2 size)
        {
            var area = new Rect(12f, 12f, size.x - ColumnWidth, size.y - 24f);
            Widgets.DrawBoxSolid(area, new Color(.055f, .068f, .084f));
            Graphic.DrawPreview(area.ContractedBy(6f));

            float x = area.xMax + 18f;
            GUI.color = Color.white;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(x, 14f, TextWidth - 25f, 34f), title.Truncate(TextWidth - 25f));
            Text.Font = GameFont.Small;
            var body = new Rect(x, 58f, TextWidth, size.y - 72f);
            float total = Math.Max(body.height, bodyHeight + 27f + noteHeight);
            var inner = new Rect(0f, 0f, total > body.height ? TextWidth - 18f : TextWidth, total);
            Widgets.BeginScrollView(body, ref scroll, inner);
            try
            {
                Widgets.Label(new Rect(0f, 0f, inner.width, bodyHeight + 4f), description);
                if (dedication.Length == 0) return;
                Widgets.DrawBoxSolid(new Rect(0f, total - noteHeight - 14f, inner.width, 1f),
                    new Color(.33f, .35f, .37f));
                GUI.color = new Color(.87f, .80f, .66f);
                Widgets.Label(new Rect(0f, total - noteHeight - 1f, inner.width, noteHeight + 4f), dedication);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
    }
}
