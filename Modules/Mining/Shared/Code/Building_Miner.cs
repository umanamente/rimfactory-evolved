using ProjectRimFactory.Common;
using ProjectRimFactory.Industry.Drills;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

public class Building_Miner : Building_ProgrammableAssembler
{
    protected override void Notify_BillStarted() => GetComp<CompDrillDisplay>()?.Refresh();

    protected override void Notify_BillEnded() => GetComp<CompDrillDisplay>()?.Refresh();

    public override void ExposeData()
    {
        base.ExposeData();
        billStack.Bills.RemoveAll(b => def.GetModExtension<ModExtension_Miner>()?.IsExcluded(b.recipe.ProducedThingDef) ?? false);
    }
}
