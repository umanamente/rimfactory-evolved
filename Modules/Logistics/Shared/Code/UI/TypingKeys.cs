using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

/// <summary>A window that stays open during the game and has text fields.</summary>
internal interface ITypingWindow
{
    /// <summary>The control name of the field that has the keyboard, or null.</summary>
    string TypingField { get; }
}

// The game reads its hotkeys before it draws the windows. A digit would also change the speed of time.
[HarmonyPatch(typeof(WindowStack), nameof(WindowStack.HandleEventsHighPriority))]
internal static class TypingKeys
{
    private static void Prefix(WindowStack __instance)
    {
        var ev = Event.current;
        if (ev.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() is not { Length: > 0 } field ||
            !__instance.Windows.Any(w => w is ITypingWindow typing && typing.TypingField == field && __instance.GetsInput(w))) return;
        switch (ev.keyCode)
        {
            case KeyCode.None or KeyCode.Escape or KeyCode.Backspace or KeyCode.Delete or
                KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.Home or KeyCode.End:
                return;
            case KeyCode.Return or KeyCode.KeypadEnter:
                UI.UnfocusCurrentControl();
                ev.Use();
                return;
        }
        // The character usually comes in an event of its own.
        if (ev.character == '\0') ev.Use();
        else ev.keyCode = KeyCode.None;
    }
}
