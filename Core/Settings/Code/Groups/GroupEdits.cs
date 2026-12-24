using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal static class GroupEdits
{
    internal static void Sync(BillStack stack)
    {
        if (stack?.billGiver is Building_ProgrammableAssembler machine)
            MachineGroups.For(machine)?.SyncFrom(machine);
    }
    internal static bool InputEvent => Event.current?.type is not (EventType.Layout or EventType.Repaint);
}

[HarmonyPatch(typeof(BillStack), nameof(BillStack.AddBill))]
internal static class GroupAddBillPatch
{
    static void Postfix(BillStack __instance) => GroupEdits.Sync(__instance);
}

[HarmonyPatch(typeof(BillStack), nameof(BillStack.Delete))]
internal static class GroupDeleteBillPatch
{
    static void Prefix(BillStack __instance)
    {
        if (__instance.billGiver is Building_ProgrammableAssembler machine) machine.PreserveWorkBill();
    }
    static void Postfix(BillStack __instance) => GroupEdits.Sync(__instance);
}

[HarmonyPatch(typeof(BillStack), nameof(BillStack.Reorder))]
internal static class GroupReorderBillPatch
{
    static void Postfix(BillStack __instance) => GroupEdits.Sync(__instance);
}

[HarmonyPatch(typeof(BillStack), nameof(BillStack.Clear))]
internal static class GroupClearBillPatch
{
    static void Prefix(BillStack __instance)
    {
        if (__instance.billGiver is Building_ProgrammableAssembler machine) machine.PreserveWorkBill();
    }
    static void Postfix(BillStack __instance) => GroupEdits.Sync(__instance);
}

[HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.RenamableLabel), MethodType.Setter)]
internal static class GroupRenameBillPatch
{
    static void Postfix(Bill_Production __instance) => GroupEdits.Sync(__instance.billStack);
}

[HarmonyPatch(typeof(BillStack), nameof(BillStack.DoListing))]
internal static class GroupListingPatch
{
    static void Prefix(out bool __state) => __state = GroupEdits.InputEvent;
    static void Postfix(BillStack __instance, bool __state)
    {
        if (__state) GroupEdits.Sync(__instance);
    }
}

[HarmonyPatch(typeof(Dialog_BillConfig), nameof(Dialog_BillConfig.DoWindowContents))]
internal static class GroupBillConfigPatch
{
    static void Prefix(out bool __state) => __state = GroupEdits.InputEvent;
    static void Postfix(Bill_Production ___bill, bool __state)
    {
        if (__state) GroupEdits.Sync(___bill.billStack);
    }
}

// Native recipe, storage, repeat-mode and worker menus apply their callbacks outside the bill window.
[HarmonyPatch(typeof(FloatMenuOption), nameof(FloatMenuOption.Chosen))]
internal static class GroupBillMenuPatch
{
    static void Postfix()
    {
        if (Current.ProgramState != ProgramState.Playing || Find.Selector == null) return;
        foreach (var machine in Find.Selector.SelectedObjects.OfType<Building_ProgrammableAssembler>())
            MachineGroups.For(machine)?.SyncFrom(machine);
        var dialog = Find.WindowStack.WindowOfType<Dialog_BillConfig>();
        if (dialog != null && AccessTools.Field(typeof(Dialog_BillConfig), "bill").GetValue(dialog) is Bill_Production bill)
            GroupEdits.Sync(bill.billStack);
    }
}

[HarmonyPatch(typeof(Bill_Production), nameof(Bill_Production.ShouldDoNow))]
internal static class GroupShouldDoBillPatch
{
    static void Postfix(Bill_Production __instance, ref bool __result)
    {
        if (__result && __instance.billStack?.billGiver is Building_ProgrammableAssembler machine &&
            MachineGroups.For(machine) is { } groups)
            __result = groups.CanStart(machine, __instance);
    }
}

[HarmonyPatch(typeof(Bill), nameof(Bill.DoInterface))]
internal static class GroupBillHintPatch
{
    static void Postfix(Bill __instance, Rect __result)
    {
        if (__instance.billStack?.billGiver is Building_ProgrammableAssembler machine &&
            MachineGroups.For(machine)?.Of(machine) != null && !BillConfiguration.RecipeAvailable(machine, __instance))
            TooltipHandler.TipRegion(__result, "RFE_MachineSettings_RecipeUnavailable".Translate());
    }
}

[HarmonyPatch(typeof(Building), nameof(Building.GetGizmos))]
internal static class MachineSettingsGizmosPatch
{
    static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Building __instance)
    {
        foreach (var gizmo in __result) yield return gizmo;
        if (!__instance.Spawned || __instance.Faction != Faction.OfPlayer) yield break;
        if (MachineSettingsSnapshot.Supports(__instance))
        {
            yield return new MachineSettingsCommand(__instance, MachineSettingsAction.Copy);
            yield return new MachineSettingsCommand(__instance, MachineSettingsAction.Paste);
        }
        if (__instance is Building_ProgrammableAssembler)
            yield return new MachineSettingsCommand(__instance, MachineSettingsAction.Group);
    }
}
