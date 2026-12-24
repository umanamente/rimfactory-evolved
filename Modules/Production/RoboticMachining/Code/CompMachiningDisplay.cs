using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common;

public sealed class CompMachiningDisplay : ThingComp
{
    private static readonly Dictionary<RecipeDef, Material> Materials = new();
    private RecipeDef automatedRecipe;

    // Automation re-enters its working effect when resuming a saved job.
    internal void SetAutomatedRecipe(RecipeDef recipe)
    {
        if (recipe == automatedRecipe) return;
        automatedRecipe = recipe;
        Refresh();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode) => automatedRecipe = null;

    public override void ReceiveCompSignal(string signal)
    {
        if (signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal
            or CompBreakdownable.BreakdownSignal)
            Refresh();
    }

    internal void Refresh()
    {
        if (parent.Spawned)
            parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
    }

    // The job driver saves workLeft. This also restores a running display
    // when loading mid-bill, without relying on another toil init event.
    private RecipeDef ActiveRecipe()
    {
        if (!((Building_WorkTable)parent).CurrentlyUsableForBills()) return null;
        if (automatedRecipe != null) return automatedRecipe;
        var cell = parent.InteractionCell;
        if (cell.InBounds(parent.Map))
            foreach (var thing in cell.GetThingList(parent.Map))
                if (thing is Pawn pawn && pawn.jobs?.curDriver is JobDriver_DoBill { ended: false, workLeft: > 0 } driver
                    && driver.job.targetA.Thing == parent)
                    return driver.job.bill?.recipe;
        return null;
    }

    private static bool Valid(Texture2D image) => image != null && image != BaseContent.BadTex;

    private static Material Screen(RecipeDef recipe)
    {
        if (Materials.TryGetValue(recipe, out var material)) return material;
        var product = recipe.ProducedThingDef ?? recipe.UIIconThing;
        var image = product == null ? null :
            ContentFinder<Texture2D>.Get("Common/TablePart_" + product.defName, false);
        if (!Valid(image)) image = product?.uiIcon;
        if (!Valid(image)) image = recipe.UIIcon;
        if (Valid(image))
            material = MaterialPool.MatFrom(image,
                DefDatabase<ShaderTypeDef>.GetNamed("RFE_MachiningDisplay").Shader, Color.white);
        return Materials[recipe] = material;
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        if (ActiveRecipe() is not { } recipe || Screen(recipe) is not { } material) return;
        var rotation = parent.Rotation;
        var center = parent.TrueCenter();
        // During manual work the ingredient stacks occupy the same cells.
        // Draw the closed work surface over them without moving any items.
        if (automatedRecipe == null)
        {
            center.y = AltitudeLayer.ItemImportant.AltitudeFor(2);
            var size = parent.def.graphicData.drawSize;
            Printer_Plane.PrintPlane(layer, center, rotation.IsHorizontal ? size.Rotated() : size,
                parent.Graphic.MatAt(rotation, parent), topVerticesAltitudeBias: 0f);
        }
        // Deck pivot (224,91), glass centre (217.5,87), 128 units per cell.
        center += rotation.FacingCell.ToVector3() * (4f / 128f)
            - rotation.RighthandCell.ToVector3() * (6.5f / 128f);
        center.z += 5f / 128f;
        center.y += .012f;
        Printer_Plane.PrintPlane(layer, center, new Vector2(185f, 74f) / 128f,
            material, rotation.AsAngle, topVerticesAltitudeBias: 0f);
    }
}

// Only attach callbacks to a bill at a table with a display. Collecting
// ingredients, queued bills and hauling the product do not light the screen.
[HarmonyPatch(typeof(JobDriver_DoBill), "MakeNewToils")]
internal static class MachiningDisplayToils
{
    private static void Postfix(JobDriver_DoBill __instance, ref IEnumerable<Toil> __result)
    {
        if (__instance.job.targetA.Thing is Building_WorkTable table
            && table.GetComp<CompMachiningDisplay>() is { } display)
            __result = Observe(__result, display);
    }

    private static IEnumerable<Toil> Observe(IEnumerable<Toil> toils, CompMachiningDisplay display)
    {
        foreach (var toil in toils)
        {
            if (toil.debugName == nameof(Toils_Recipe.DoRecipeWork))
            {
                toil.AddPreInitAction(display.Refresh);
                toil.AddFinishAction(display.Refresh);
            }
            yield return toil;
        }
    }
}
