using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common;

// The display is part of the static map mesh. Only changes to power, links or
// work invalidate it. The game clock and the entire trace live in the shader.
public sealed class CompResearchDisplay : ThingComp
{
    // The red channel selects motion. All four orientations share one material.
    private static readonly Color32 Idle = new(0, 255, 255, 255);
    private static readonly Color32[] IdleColors = [Idle, Idle, Idle, Idle];
    private static Material display;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        var facility = parent.GetComp<CompFacility>();
        facility.OnLinkAdded += LinkChanged;
        facility.OnLinkRemoved += LinkChanged;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode)
    {
        var facility = parent.GetComp<CompFacility>();
        facility.OnLinkAdded -= LinkChanged;
        facility.OnLinkRemoved -= LinkChanged;
    }

    private void LinkChanged(CompFacility facility, Thing bench) => Invalidate();

    public override void ReceiveCompSignal(string signal)
    {
        if (signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal)
            Invalidate();
    }

    private void Invalidate()
    {
        if (parent.Spawned)
            parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
    }

    internal static void WorkChanged(Building_ResearchBench bench)
    {
        if (bench?.Spawned != true) return;
        bench.GetComp<CompResearchDisplay>()?.Invalidate();
        var links = bench.GetComp<CompAffectedByFacilities>()?.LinkedFacilitiesListForReading;
        if (links == null) return;
        foreach (var facility in links)
            facility.TryGetComp<CompResearchDisplay>()?.Invalidate();
    }

    // Query the current worker when the section prints, including after a
    // reload or a relink while another bench is already being used.
    private static bool InUse(Thing bench)
    {
        if (!bench.Spawned) return false;
        var cell = bench.InteractionCell;
        if (!cell.InBounds(bench.Map)) return false;
        foreach (var thing in cell.GetThingList(bench.Map))
        {
            if (thing is Pawn pawn && pawn.jobs?.curDriver is JobDriver_Research { ended: false } driver &&
                driver.job.targetA.Thing == bench && driver.ActiveSkill == SkillDefOf.Intellectual)
                return true;
            if (thing is Building_AutoMachineTool machine && machine.IsResearching(bench))
                return true;
        }
        return false;
    }

    private bool Researching
    {
        get
        {
            if (InUse(parent)) return true;
            foreach (var bench in parent.GetComp<CompFacility>().LinkedBuildings)
                if (bench is Building_ResearchBench && InUse(bench)) return true;
            return false;
        }
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        if (!parent.GetComp<CompPowerTrader>().PowerOn) return;
        display ??= MaterialPool.MatFrom(BaseContent.WhiteTex,
            DefDatabase<ShaderTypeDef>.GetNamed("RFE_ResearchDisplay").Shader, Color.white);
        // Glass in the 1254-unit artwork. Width runs along the keyboard.
        // At Rot4.South the tilted glass is visible above the rear bracket.
        const float unit = 2f / 1254f;
        var rotation = parent.Rotation;
        var (x, z, width, height) = rotation.AsInt switch
        {
            0 => (   0, 130, 1066, 476), // Operator below
            1 => ( 128,  16, 1024, 468), // Left
            2 => (   0, -46, 1044, 254), // Above
            _ => (-145,   8, 1040, 428)  // Right
        };
        var offset = new Vector3(x * unit, .012f, z * unit);
        Printer_Plane.PrintPlane(layer, parent.TrueCenter() + offset, new Vector2(width, height) * unit,
            display, rotation.AsAngle, colors: Researching ? null : IdleColors, topVerticesAltitudeBias: 0f);
    }
}

[HarmonyPatch(typeof(JobDriver_Research), "MakeNewToils", MethodType.Enumerator)]
internal static class ResearchDisplayToils
{
    // Hook just the research work effect, leaving travel, the progress bar
    // and skill/progress calculations to the original job.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var original = AccessTools.Method(typeof(ToilEffects), nameof(ToilEffects.WithEffect),
            [typeof(Toil), typeof(EffecterDef), typeof(TargetIndex), typeof(Color?)]);
        var replacement = AccessTools.Method(typeof(ResearchDisplayToils), nameof(WithResearchEffect));
        return instructions.MethodReplacer(original, replacement);
    }

    private static Toil WithResearchEffect(Toil toil, EffecterDef effect, TargetIndex target, Color? color)
    {
        if (effect != EffecterDefOf.Research) return toil.WithEffect(effect, target, color);

        Building_ResearchBench Bench() => toil.actor.CurJob?.GetTarget(target).Thing as Building_ResearchBench;
        void Refresh() => CompResearchDisplay.WorkChanged(Bench());
        toil.AddPreInitAction(Refresh);
        toil.AddFinishAction(Refresh);
        // WithEffect resolves its factory once when work begins. Only the
        // terminal gets the sound without the flying paper over the screen.
        return toil.WithEffect(() =>
        {
            if (Bench()?.GetComp<CompResearchDisplay>() == null) return effect;
            return DefDatabase<EffecterDef>.GetNamed("RFE_TerminalResearch");
        }, target, color);
    }
}
