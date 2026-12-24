using ProjectRimFactory.Common;
using ProjectRimFactory.Industry;
using ProjectRimFactory.Industry.Drills;
using RimWorld;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

public class Building_Miner : Building_ProgrammableAssembler
{
    protected override void Notify_BillStarted() => GetComp<CompDrillDisplay>()?.Refresh();

    protected override void Notify_BillEnded() => GetComp<CompDrillDisplay>()?.Refresh();

    // Placement forbids the product only after this callback. Chunks in the base game
    // cannot be forbidden, so that setting must not stop the hauling order.
    public override void EffectOnPlaceThing(Thing t)
    {
        base.EffectOnPlaceThing(t);
        if (!ForbidOnPlacing(t) || t.TryGetComp<CompForbiddable>() == null)
            GetComp<CompChunkHauling>()?.Delivered(t);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        billStack.Bills.RemoveAll(b => def.GetModExtension<ModExtension_Miner>()?.IsExcluded(b.recipe.ProducedThingDef) ?? false);
    }
}
