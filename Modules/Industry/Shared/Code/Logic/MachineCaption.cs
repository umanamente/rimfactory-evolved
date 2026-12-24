using System;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    public sealed partial class CompIndustrialDisplay
    {
        private GUIStyle style;
        private GUIContent content;
        private MapDisplayText lettering;
        private string fitted;
        private int labelWidth, labelHeight;

        private static string PartCaption(ThingDef product)
        {
            string key = product.defName switch
            {
                "PRF_RoboticArm" => "RFE_PartArm",
                "PRF_MachineFrame_I" => "RFE_PartFrameSmall",
                "PRF_MachineFrame_II" => "RFE_PartFrameMedium",
                "PRF_MachineFrame_III" => "RFE_PartFrameLarge",
                _ => null
            };
            // Preserve the local item name when no compact translation is available.
            if (key != null && LanguageDatabase.activeLanguage.HaveTextForKey(key))
                return key.Translate();
            return product.LabelCap;
        }

        private string ShortName(RecipeDef recipe, ThingDef product, Thing input)
        {
            if (Model == IndustrialModel.Parts && product != null) return PartCaption(product);
            if (Model == IndustrialModel.Refinery && product != null && recipe.products is { Count: 1 })
                return $"{product.LabelCap} ×{recipe.products[0].count}";
            string key = recipe.defName switch
            {
                "PRF_Recycle_Weapon" => "RFE_RecycleWeapon",
                "PRF_Recycle_Apparel" => "RFE_RecycleApparel",
                "PRF_Destroy_Chunks" => "RFE_RecycleChunks",
                "PRF_Destroy_Anything" => "RFE_RecycleWaste",
                "ButcherCorpseMechanoid" => "RFE_RecycleMech",
                "Make_SculptureSmall" => "RFE_PrintSmall",
                "Make_SculptureLarge" => "RFE_PrintLarge",
                "Make_SculptureGrand" => "RFE_PrintGrand",
                _ => null
            };
            if (key != null) return key.Translate();
            if (Model == IndustrialModel.Mason && input?.def.defName is { Length: > 5 } chunk &&
                chunk.StartsWith("Chunk", StringComparison.Ordinal) &&
                DefDatabase<ThingDef>.GetNamedSilentFail(chunk[5..]) is { } rock &&
                rock.building?.mineableThing == input.def)
                return rock.LabelCap;
            if (Model == IndustrialModel.Mason && input?.def.butcherProducts is { Count: > 0 } products &&
                products[0].thingDef.stuffProps?.stuffAdjective is { Length: > 0 } stoneName)
                return stoneName.CapitalizeFirst();
            return (product?.label ?? recipe.label).CapitalizeFirst();
        }

        // The map shader leaves room for lettering only when the screen is large enough.
        private void DrawCaption(MachineGraphics.Canvas canvas)
        {
            if (!Titled || !Machine.DrawStatus) return;
            bool broken = breakdown?.BrokenDown == true;
            if (!Powered) return;
            string text = broken ? "RFE_MachineFault".Translate().ToString() :
                current != null || showingOutput
                    ? caption : "RFE_MachineIdle".Translate().ToString();
            if (string.IsNullOrEmpty(text)) return;
            float pixels = Find.CameraDriver.CellSizePixels;
            float u = pixels / UnitsPerCell;
            var (rect, size) = Model switch
            {
                IndustrialModel.Refinery => (new Rect(111, 234, 123, 27), 19.5f),
                IndustrialModel.Parts when current == null && !showingOutput =>
                    (new Rect(59, PartsScreenTop + 22, 182, 34), 22f),
                IndustrialModel.Parts =>
                    (new Rect(116, PartsScreenTop + 12, 139, 47), 22f),
                _ => (new Rect(115, 208, 128, 39), 24f)
            };
            style ??= new GUIStyle
            {
                font = Resources.Load<Font>("Fonts/Arial_small"), alignment = TextAnchor.MiddleCenter,
                wordWrap = false, clipping = TextClipping.Clip
            };
            content ??= new GUIContent();
            int w = (int)(rect.width * u), h = (int)(rect.height * u);
            if (fitted != text || w != labelWidth || h != labelHeight)
            {
                labelWidth = w;
                labelHeight = h;
                fitted = content.text = text;
                style.fontSize = Math.Max(6,(int)(size*u));
                if (Model == IndustrialModel.Parts && style.CalcSize(content).x > labelWidth)
                {
                    // Balance long product names across two lines before reducing the font.
                    string best = text;
                    float width = style.CalcSize(content).x;
                    for (int i = 1; i < text.Length - 1; i++)
                    {
                        if (text[i] != ' ') continue;
                        content.text = text[..i] + "\n" + text[(i + 1)..];
                        float candidate = style.CalcSize(content).x;
                        if (candidate >= width) continue;
                        best = content.text;
                        width = candidate;
                    }
                    content.text = best;
                }
                while (style.fontSize > 6 && (style.CalcSize(content).x > labelWidth ||
                    (Model == IndustrialModel.Parts && style.CalcSize(content).y > labelHeight)))
                    style.fontSize--;
                for (int n = text.Length - 1; n > 0 && style.CalcSize(content).x > labelWidth; n--)
                    content.text = text[..n] + "…";
            }
            lettering ??= new MapDisplayText();
            lettering.Draw(canvas.Position(rect.center, 10), rect.size / UnitsPerCell,
                content.text, style.font, style.fontSize / pixels);
        }
    }
}
