using ProjectRimFactory.Common;
using ProjectRimFactory.Industry;
using ProjectRimFactory.Industry.Drills;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

public class Building_Miner : Building_ProgrammableAssembler
{
    protected override void Notify_BillStarted() => GetComp<CompDrillDisplay>()?.Refresh();

    protected override void Notify_BillEnded() => GetComp<CompDrillDisplay>()?.Refresh();

    // Placement forbids the product only after this callback.
    public override void EffectOnPlaceThing(Thing t)
    {
        base.EffectOnPlaceThing(t);
        if (!ForbidOnPlacing(t)) GetComp<CompChunkHauling>()?.Delivered(t);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        billStack.Bills.RemoveAll(b => def.GetModExtension<ModExtension_Miner>()?.IsExcluded(b.recipe.ProducedThingDef) ?? false);
    }
}
