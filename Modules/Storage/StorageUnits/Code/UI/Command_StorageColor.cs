using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage.UI;

internal sealed class Command_StorageColor : Command_Action
{
    private readonly StorageAppearance appearance;
    private List<StorageAppearance> targets;

    internal Command_StorageColor(StorageAppearance appearance)
    {
        this.appearance = appearance;
        defaultLabel = "RFE_DisplayColor".Translate();
        defaultDesc = "RFE_DisplayColorTip".Translate();
        icon = StorageDisplay.Icon;
        alsoClickIfOtherInGroupClicked = false;
        action = OpenPalette;
    }

    public override void MergeWith(Gizmo other)
    {
        if (other is Command_StorageColor color)
        {
            targets ??= [appearance];
            targets.Add(color.appearance);
        }
    }

    private void OpenPalette()
    {
        targets ??= [appearance];
        var options = new List<FloatMenuOption>(StorageAppearance.Palette.Length);
        foreach (var (rgb, labelKey) in StorageAppearance.Palette)
        {
            bool current = targets.TrueForAll(a => a.HasUniformColor(rgb));
            options.Add(new FloatMenuOption(labelKey.Translate(), () =>
            {
                foreach (var target in targets) target.SetColor(-1, rgb);
            }, BaseContent.WhiteTex, StorageDisplay.Unpack(rgb),
                extraPartWidth: current ? 26f : 0f, extraPartOnGUI: current ? DrawCheck : null,
                extraPartRightJustified: true));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static bool DrawCheck(Rect rect)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y + 5f, 20f, 20f), Widgets.GetCheckboxTexture(true));
        return false;
    }
}
