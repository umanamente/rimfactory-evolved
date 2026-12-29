using ProjectRimFactory.Common;
using ProjectRimFactory.Skins;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

public partial class Building_AutoMachineTool
{
    // The first ten slots represent a running job. Keep in sync with Art/SAL/Export.cjs.
    private enum SalGlyph : byte
    {
        Leather, Chip, Crystal, Bust, Statue, Meal, Blocks, Ingot, Drill, Research,
        Idle, Ingredients, Skill, Bench, Disconnected, Output, Broken, Product
    }

    private static Material screenMaterial;

    // Copied immediately into the section mesh by Printer_Plane. All machines share the atlas.
    private static readonly Vector2[] ScreenCorners = new Vector2[4];
    private static readonly Color32[] ScreenData = new Color32[4];

    private void DisplayChanged()
    {
        if (Spawned) Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
    }

    protected override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal
            or "Breakdown" or "Repaired" or "FlickedOn" or "FlickedOff")
            DisplayChanged();
    }

    private SalGlyph DisplayGlyph()
    {
        if (State == WorkingState.Placing) return PlacementFailed ? SalGlyph.Output : SalGlyph.Idle;
        if (salTarget == null) return SalGlyph.Disconnected;
        if (!salTarget.HasReservation || pausedWorkTicks >= 0) return SalGlyph.Bench;
        if (State == WorkingState.Working)
        {
            if (salTarget is SAL_TargetDeepDrill) return SalGlyph.Drill;
            if (salTarget is SAL_TargetResearch) return SalGlyph.Research;
            var product = (salTarget as SAL_TargetWorktable)?.ActiveProduct;
            if (product?.IsIngestible == true) return SalGlyph.Meal;
            if (product?.defName.StartsWith("Blocks", System.StringComparison.Ordinal) == true) return SalGlyph.Blocks;
            return product?.defName switch
            {
                "Steel" or "Plasteel" or "Silver" or "Gold" => SalGlyph.Ingot,
                "Leather_Patch" => SalGlyph.Leather,
                "SculptureSmall" => SalGlyph.Bust,
                "SculptureLarge" or "SculptureGrand" => SalGlyph.Statue,
                "ComponentIndustrial" or "ComponentSpacer" or "PRF_ElectronicChip_I"
                    or "PRF_ElectronicChip_II" or "PRF_ElectronicChip_III" => SalGlyph.Chip,
                _ when product?.uiIcon != null && product.uiIcon != BaseContent.BadTex => SalGlyph.Product,
                _ => def.defName switch
                {
                    "PRF_AutoCrafterSimple" => SalGlyph.Leather,
                    "PRF_GodlyCrafter" => SalGlyph.Crystal,
                    "PRF_TheArtMachine" => SalGlyph.Bust,
                    "PRF_TheArtMaster" => SalGlyph.Statue,
                    "PRF_SALAutoCooker" => SalGlyph.Meal,
                    "PRF_OverclockedAutoAssembler" => SalGlyph.Blocks,
                    "PRF_OverclockedAutoAssemblerII" => SalGlyph.Ingot,
                    "PRF_SALAutoMinerI" => SalGlyph.Drill,
                    _ => SalGlyph.Chip
                }
            };
        }
        return startIssue switch
        {
            SalStartIssue.Ingredients => SalGlyph.Ingredients,
            SalStartIssue.Skill => SalGlyph.Skill,
            SalStartIssue.Bench => SalGlyph.Bench,
            _ => SalGlyph.Idle
        };
    }

    public override void Print(SectionLayer layer)
    {
        base.Print(layer);
        if (layer is not SectionLayer_ThingsGeneral || !Spawned) return;
        bool broken = this.IsBrokenDown();
        var skin = SkinLayers.Of(def);
        if (!broken && !MotorPowered)
        {
            skin?.Print(layer, this, "off");
            return;
        }
        var glyph = broken ? SalGlyph.Broken : DisplayGlyph();
        screenMaterial ??= MaterialPool.MatFrom(ContentFinder<Texture2D>.Get("SAL3/Series/Symbols"),
            DefDatabase<ShaderTypeDef>.GetNamed("RFE_SalDisplay").Shader, Color.white);
        // Preserve the product silhouette on other workbenches, including modded recipes.
        var material = glyph == SalGlyph.Product
            ? MaterialPool.MatFrom(((SAL_TargetWorktable)salTarget).ActiveProduct.uiIcon, screenMaterial.shader, Color.white)
            : screenMaterial;
        bool paused = glyph == SalGlyph.Bench && pausedWorkTicks >= 0;
        bool meter = glyph < SalGlyph.Idle || glyph == SalGlyph.Product || paused;
        // Signs identify the four corners. Magnitudes are the raw job inputs, never a
        // CPU progress reading. The clock origin is in TicksGame, including after loading.
        float work = meter && TotalWorkAmount > 0 ? TotalWorkAmount : 1f;
        float rate = meter ? WorkAmountPerTick : 1f;
        float origin = paused ? pausedWorkTicks : meter ? Find.TickManager.TicksGame - ElapsedWorkTicks : 0;
        if (skin != null)
        {
            skin.Print(layer, this, broken ? "broken" : meter && !paused ? "working" : glyph == SalGlyph.Idle ? "idle" : "problem",
                work, meter ? rate : 0, origin, paused, (salTarget as SAL_TargetWorktable)?.ActiveProduct?.uiIcon);
            if (skin.Hides("screen")) return;
        }
        ScreenCorners[0] = new(-work, -rate);
        ScreenCorners[1] = new(-work, rate);
        ScreenCorners[2] = new(work, rate);
        ScreenCorners[3] = new(work, -rate);
        var data = new Color32((byte)glyph, (byte)Rotation.AsInt, paused ? (byte)255 : (byte)0, 255);
        System.Array.Fill(ScreenData, data);

        // Screen rectangle (30,78)–(210,196) in the 240-unit artwork.
        var center = this.TrueCenter() - Rotation.FacingCell.ToVector3() * (17f / 240f);
        center.y += .012f;
        Printer_Plane.PrintPlane(layer, center, new Vector2(180f, 118f) / 240f, material,
            Rotation.AsAngle, uvs: ScreenCorners, colors: ScreenData, topVerticesAltitudeBias: 0f, uvzPayload: origin);
    }
}
