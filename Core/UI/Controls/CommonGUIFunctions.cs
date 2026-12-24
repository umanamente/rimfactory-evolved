using LudeonTK;
using UnityEngine;

namespace ProjectRimFactory.Common;

internal static class CommonGUIFunctions
{
    public static void Label(Rect rect, string label, GUIStyle gUIStyle) =>
        GUI.Label(UIScaling.AdjustRectToUIScaling(rect), label ?? string.Empty, gUIStyle);
}
