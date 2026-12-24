using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

public sealed class CompManualBillSignal : ThingComp
{
    public override void DrawGUIOverlay()
    {
        var bench = (Building_WorkTable)parent;
        int now = Find.TickManager.TicksGame;
        // WorkGiver_DoBill sets a cooldown after a pawn fails to collect ingredients.
        // Never search the colony or ask a pawn for a job from the GUI.
        foreach (var bill in bench.BillStack.Bills)
        {
            if (bill.nextTickToSearchForIngredients <= now || bill.suspended ||
                bill is Bill_Production { paused: true } || bill.recipe.ingredients.Count == 0) continue;
            if (bench.CurrentlyUsableForBills() && !bench.Map.reservationManager.IsReserved(bench))
                MachineOverlay.Draw(bench, MachineIssue.Ingredients, order: bill);
            return;
        }
    }
}
