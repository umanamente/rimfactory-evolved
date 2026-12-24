using ProjectRimFactory.Common;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Storage.UI.StockDrawing;

namespace ProjectRimFactory.Storage.UI;

public partial class ITab_Items
{
    private static readonly FloatMenuOptionProvider[] Orders =
    [
        new FloatMenuOptionProvider_Ingest(),
        new FloatMenuOptionProvider_Equip(),
        new FloatMenuOptionProvider_Wear(),
        new FloatMenuOptionProvider_LoadCaravan()
    ];

    private void DrawEntry(Rect r, StockEntry e, int n)
    {
        var item = e.Item;
        bool narrow = r.width < 560;
        float x = r.xMax - (narrow ? 201 : 270);
        if (e.Stack.Destroyed || item.Destroyed) { changed = true; return; }
        if (Paint)
        {
            Widgets.DrawBoxSolid(r, Mouse.IsOver(r) ? Hover : n % 2 == 1 ? Slot : Well);
            Item(new Rect(6, r.y + 3, 37, 37), item);
            var text = new Rect(50, r.y, x - (item.def.useHitPoints ? 125 : 55), 42);
            Left(text, e.Stack.LabelCap.ToString(), Color.white, narrow ? GameFont.Tiny : GameFont.Small);
            if (Mouse.IsOver(text)) TooltipHandler.TipRegion(text, e.Stack.LabelCap.ToString());
            if (item.def.useHitPoints)
            {
                float hp = (float)item.HitPoints / Mathf.Max(1, item.MaxHitPoints);
                var health = new Rect(x - 68, r.y + 4, 56, 26);
                Label(health, hp.ToString("P0"), Soft);
                Widgets.DrawBoxSolid(new Rect(health.x, r.y + 31, 56, 3), Border);
                Widgets.DrawBoxSolid(new Rect(health.x, r.y + 31, 56 * Mathf.Clamp01(hp), 3), hp < .5f ? Red : Blue);
                if (Mouse.IsOver(health)) TooltipHandler.TipRegion(health, T("Durability") + " " + item.HitPoints + " / " + item.MaxHitPoints);
            }
        }
        Widgets.InfoCardButton(x, r.y + 9, item);
        if (e.Stack.Spawned && Icon(new Rect(x + 34, r.y + 7, 28, 28), TexButton.ToggleLog, T("Actions")))
            OrdersMenu(e.Stack);
        if (Button(new Rect(x + 69, r.y + 6, 94, 31), T(e.Locked ? "Allow" : "Forbid"), e.Locked, e.CanLock))
        {
            if (Present(e.Stack))
            {
                e.Stack.SetForbidden(!e.Locked, false);
                changed = true;
            }
        }
        bool eject = narrow
            ? Icon(new Rect(x + 167, r.y + 6, 31, 31), TexButton.Drop, T("Drop"))
            : Button(new Rect(x + 169, r.y + 6, 94, 31), T("Drop"));
        if (eject) Eject(e.Stack);
    }

    private bool Present(Thing thing) => storage == Target && !thing.Destroyed && storage.StoredItems.Contains(thing);

    private void OrdersMenu(Thing stack)
    {
        List<FloatMenuOption> options = [];
        foreach (var pawn in storage.Map.mapPawns.FreeColonists)
        {
            if (!pawn.Spawned || !pawn.IsColonistPlayerControlled || pawn.Downed || !pawn.CanTakeOrder) continue;
            options.Add(new FloatMenuOption(pawn.LabelShortCap, () =>
            {
                if (!Present(stack)) return;
                var orders = ChoicesForThing(stack, pawn, stack.LabelShort);
                if (orders.Count > 0) Find.WindowStack.Add(new FloatMenu(orders));
                else Messages.Message(T("NoOrders"), MessageTypeDefOf.RejectInput, false);
            }));
        }
        if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        else Messages.Message(T("NoOrders"), MessageTypeDefOf.RejectInput, false);
    }

    // Keep the public entry point. Ask the game's providers only about the selected stack.
    public static List<FloatMenuOption> ChoicesForThing(Thing thing, Pawn pawn, string thingLabelShort)
    {
        List<FloatMenuOption> result = [];
        if (!thing.Spawned || !pawn.Spawned || thing.Map != pawn.Map || !pawn.CanTakeOrder) return result;
        var context = new FloatMenuContext([pawn], thing.Position.ToVector3Shifted(), thing.Map);
        context.ClickedThings.Clear();
        context.ClickedThings.Add(thing);
        var previous = FloatMenuMakerMap.currentProvider;
        try
        {
            foreach (var provider in Orders)
            {
                FloatMenuMakerMap.currentProvider = provider;
                if (!provider.SelectedPawnValid(pawn, context) || !provider.Applies(context) ||
                    !provider.TargetThingValid(thing, context)) continue;
                result.AddRange(provider.GetOptionsFor(thing, context));
            }
        }
        finally { FloatMenuMakerMap.currentProvider = previous; }
        return result;
    }

    private Ejection undo;

    private sealed record Ejection(Thing Stack, IntVec3 Cell, int Amount)
    {
        internal bool Valid(ILinkableStorageParent target) => Stack.Spawned && Stack.Map == target.Map &&
            Stack.Position == Cell && Stack.stackCount == Amount && !target.HoldsPos(Cell);
    }

    private void Eject(Thing stack)
    {
        if (!Present(stack)) return;
        int count = stack.stackCount;
        changed = true;
        undo = null;
        bool placed = SelThing is Building_StorageUnitIOBase port && port.OutputItem(stack);
        if (!placed && Present(stack)) placed = storage.OutputItem(stack);
        if (!placed) Messages.Message(T("Failed"), MessageTypeDefOf.RejectInput, false);
        else if (stack.Spawned && stack.stackCount == count)
            undo = new Ejection(stack, stack.Position, count);
    }

    private void DrawUndo(Rect r)
    {
        var item = undo.Stack;
        Left(new Rect(r.x, r.y, r.width - 125, 28), "RFE_Stock_Ejected".Translate(item.LabelCap), Soft);
        if (!Button(new Rect(r.xMax - 120, r.y, 120, 28), T("Undo"))) return;
        if (undo.Valid(storage) && storage.CanReceiveThing(item) && !StockReservations.Busy(storage.Map, item))
        {
            storage.HandleNewItem(item);
            changed = true;
            undo = null;
        }
        else Messages.Message(T("ReturnFailed"), MessageTypeDefOf.RejectInput, false);
    }
}
