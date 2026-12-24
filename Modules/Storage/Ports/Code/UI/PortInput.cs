using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI.Ports;

internal sealed partial class PortWindow
{
    private void Hit(string id, Rect rect, Action click) => hits[id] = (rect, click);

    public override void OnCancelKeyPressed()
    {
        Event.current.Use();
        Back();
    }

    private void Back()
    {
        if (page == Page.Storage)
            BackToMain();
        else
            Close();
    }

    private string FieldControlName => $"RFE_Port_{ID}_{activeField}";

    private void StartField(Field input, Rect rect, string value)
    {
        activeField = input;
        buffer = value;
        invalidNumber = false;
        GUI.FocusControl(FieldControlName);
        EditField(rect);
    }

    private void EndField()
    {
        if (activeField != Field.None && GUI.GetNameOfFocusedControl() == FieldControlName)
            GUI.FocusControl(null);
        activeField = Field.None;
    }

    // The game handles global shortcuts (including time speed) before the
    // window stack is drawn. Route keyboard events to the active editor first.
    [HarmonyPatch(typeof(WindowStack), nameof(WindowStack.HandleEventsHighPriority))]
    private static class FieldKeyboardInput
    {
        private static void Prefix(WindowStack __instance)
        {
            var ev = Event.current;
            if (ev.type == EventType.KeyDown && ev.keyCode != KeyCode.Escape &&
                __instance.WindowOfType<PortWindow>() is { } window && window.activeField != Field.None &&
                __instance.GetsInput(window) && window.Active)
            {
                if (GUI.GetNameOfFocusedControl() == window.FieldControlName)
                    window.HandleFieldKey(ev);
                else
                    window.EndField();
            }
        }
    }

    private void HandleFieldKey(Event ev)
    {
        if (ev.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
        {
            if (!invalidNumber || activeField == Field.Search)
                EndField();
        }
        else
            EditField(fieldRect);
        ev.Use();
    }

    // A native text control also activates the platform's text input service.
    private void EditField(Rect rect)
    {
        fieldRect = rect;
        var font = Text.Font;
        Text.Font = GameFont.Small;
        GUI.SetNextControlName(FieldControlName);
        var next = Widgets.TextField(rect.ContractedBy(2), buffer, activeField == Field.Search ? 36 : 10);
        Text.Font = font;
        if (next == buffer)
            return;
        if (activeField == Field.Search)
        {
            search = buffer = next;
            storeScroll = Vector2.zero;
        }
        else if (next.Length == 0 || next.All(char.IsAsciiDigit) && int.TryParse(next, out _))
        {
            buffer = next;
            invalidNumber = !int.TryParse(buffer, out int number) || !ChangePorts(activeField == Field.Minimum
                ? new PortEdit { Min = number, UseMin = true }
                : new PortEdit { Max = number, UseMax = true });
        }
    }

    // Intercept the map press before the selector starts a drag. Control bounds
    // are the ones actually painted, including search and scrolling changes.
    public override void ExtraOnGUI()
    {
        var ev = Event.current;
        if (!Find.WindowStack.GetsInput(this) || !Active)
            return;
        if (activeField != Field.None && GUI.GetNameOfFocusedControl() != FieldControlName)
            EndField();
        if (page == Page.Storage && ev.type != EventType.Repaint)
            StoreRows(FilteredStores(), false);
        if (activeField != Field.None && ev.type is not (EventType.Repaint or EventType.Used))
        {
            if (ev.type == EventType.MouseDown && (ev.button != 0 || !fieldRect.Contains(Cursor)))
                EndField();
            else
            {
                bool fieldClick = ev.type == EventType.MouseDown;
                EditField(fieldRect);
                if (fieldClick)
                {
                    ev.Use();
                    return;
                }
            }
        }
        if (ev.type != EventType.MouseDown || ev.button > 1)
            return;
        bool back = ev.button == 1;
        ev.Use();
        if (back)
        {
            Back();
            return;
        }
        EndField();
        if (!panel.Contains(Cursor))
        {
            if (MapTarget() is { } target)
                Pick(target);
            else
                Close();
            return;
        }
        foreach (var (area, action) in hits.Values)
        {
            if (!area.Contains(Cursor))
                continue;
            action();
            return;
        }
    }

    public override void WindowOnGUI()
    {
        if (Event.current.type == EventType.Repaint && Active)
            DoWindowContents(panel);
    }
}
