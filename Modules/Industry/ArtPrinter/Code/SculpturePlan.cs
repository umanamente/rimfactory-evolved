using System;
using ProjectRimFactory.Common.MachineSettings;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    // One choice per iteration. Never modify the repeating bill, allocate a
    // speculative Thing, or consume random numbers from the simulation.
    internal sealed class SculpturePlan
    {
        private string productName, styleName, path;
        private int slot = -1;
        private int? requested;
        private bool resolved;
        internal Texture2D Preview { get; private set; }

        internal void Expose()
        {
            Scribe_Values.Look(ref productName, "rfePrintProduct");
            Scribe_Values.Look(ref styleName, "rfePrintStyle");
            Scribe_Values.Look(ref path, "rfePrintPath");
            Scribe_Values.Look(ref slot, "rfePrintSlot", -1);
            Scribe_Values.Look(ref requested, "rfePrintRequest");
        }

        internal void Clear()
        {
            productName = styleName = path = null;
            requested = null;
            slot = -1;
            Preview = null;
            resolved = false;
        }

        internal bool AppliesTo(Bill bill) => requested == bill.graphicIndexOverride &&
            bill.precept == null && styleName == BillConfiguration.ProductStyle(bill, bill.recipe.ProducedThingDef)?.defName;

        private static bool Supported(ThingDef def)
        {
            if (def?.graphicData == null || def.thingClass?.Assembly != typeof(Thing).Assembly ||
                def.randomStyleChance > 0 && !def.randomStyle.NullOrEmpty()) return false;
            if (def.modExtensions != null)
                foreach (var ext in def.modExtensions)
                    if (ext.GetType().Assembly != typeof(Thing).Assembly) return false;
            return true;
        }

        private static bool Usable(Graphic graphic) => graphic != null &&
            (graphic.GetType() == typeof(Graphic_Single) || graphic.GetType() == typeof(Graphic_Multi));

        internal void Resolve(Bill bill, int? seed = null)
        {
            if (resolved && seed == null) return;
            resolved = true;
            Preview = null;
            try
            {
                var product = bill.recipe.ProducedThingDef;
                if (!Supported(product) || bill.precept != null || bill.recipe.products[0].count != 1) return;
                var style = BillConfiguration.ProductStyle(bill, product);
                if (seed.HasValue)
                {
                    productName = product.defName;
                    styleName = style?.defName;
                    requested = bill.graphicIndexOverride;
                }
                else if (productName != product.defName || styleName != style?.defName ||
                    requested != bill.graphicIndexOverride || path == null) return;

                var graphic = style?.Graphic ?? product.graphicData.Graphic;
                if (graphic?.GetType() == typeof(Graphic_Random))
                {
                    var set = (Graphic_Random)graphic;
                    int count = set.SubGraphicsCount;
                    if (count == 0) return;
                    if (seed.HasValue)
                    {
                        slot = requested ?? MachineMotion.Variant(seed.Value, count);
                        if (slot < 0 || slot >= count) return;
                    }
                    else if (slot < 0 || slot >= count || set.SubGraphicAtIndex(slot).path != path)
                    {
                        // A texture pack may have inserted an earlier filename.
                        // Never reinterpret an explicit player selection.
                        if (requested.HasValue) return;
                        slot = -1;
                        for (int i = 0; i < count; i++)
                            if (set.SubGraphicAtIndex(i).path == path) { slot = i; break; }
                        if (slot < 0) return;
                    }
                    graphic = set.SubGraphicAtIndex(slot);
                }
                if (!Usable(graphic) || graphic == BaseContent.BadGraphic ||
                    !seed.HasValue && graphic.path != path) return;
                var texture = graphic.MatAt(Rot4.South)?.mainTexture as Texture2D;
                if (texture == null || texture == BaseContent.BadTex) return;
                path = graphic.path;
                Preview = texture;
            }
            catch (Exception e)
            {
                Log.WarningOnce($"[RimFactory] Using frosted glass for {bill.recipe}: {e.Message}", 172055);
            }
        }

        internal void ProductOptions(Bill bill, out ThingStyleDef style, out int? index)
        {
            style = null;
            index = bill.graphicIndexOverride;
            try
            {
                var product = bill.recipe.ProducedThingDef;
                style = BillConfiguration.ProductStyle(bill, product);
                if (product == null || index.HasValue || bill.precept != null) return;
                Resolve(bill);
                if (Preview != null && slot >= 0 && styleName == style?.defName &&
                    productName == product.defName && requested == null &&
                    (style?.Graphic ?? product.graphicData.Graphic) is Graphic_Random set &&
                    slot < set.SubGraphicsCount && set.SubGraphicAtIndex(slot).path == path)
                    index = slot;
            }
            catch (Exception e)
            {
                Log.WarningOnce($"[RimFactory] Could not resolve print style: {e.Message}", 172056);
            }
        }
    }
}
