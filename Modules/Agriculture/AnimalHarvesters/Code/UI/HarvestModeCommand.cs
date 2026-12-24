using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation;

internal enum AnimalHarvestMode
{
    Both,
    Shearing,
    Milking
}

[StaticConstructorOnStartup]
internal sealed class HarvestModeCommand : Command_Action
{
    private static readonly Texture2D BothIcon = ContentFinder<Texture2D>.Get("PRFUi/HarvesterModeBoth");
    private static readonly Texture2D ShearingIcon = ContentFinder<Texture2D>.Get("PRFUi/HarvesterModeShearing");
    private static readonly Texture2D MilkingIcon = ContentFinder<Texture2D>.Get("PRFUi/HarvesterModeMilking");
    private static readonly AnimalHarvestMode[] Modes = [AnimalHarvestMode.Shearing, AnimalHarvestMode.Milking, AnimalHarvestMode.Both];

    private readonly List<Building_GenericBodyResourceGatherer> targets;

    internal HarvestModeCommand(Building_GenericBodyResourceGatherer machine)
    {
        targets = [machine];
        defaultDesc = "RFE_HarvesterModeTip".Translate();
        iconDrawScale = .85f;
        iconOffset = new Vector2(0f, -.07f);
        alsoClickIfOtherInGroupClicked = false;
        action = OpenMenu;
        UpdateDisplay();
    }

    public override bool GroupsWith(Gizmo other) => other is HarvestModeCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    public override void MergeWith(Gizmo other)
    {
        if (other is HarvestModeCommand command)
        {
            targets.AddRange(command.targets);
            UpdateDisplay();
        }
    }

    private static string ModeLabel(AnimalHarvestMode mode) => (mode switch
    {
        AnimalHarvestMode.Shearing => "RFE_HarvesterModeShearing",
        AnimalHarvestMode.Milking => "RFE_HarvesterModeMilking",
        _ => "RFE_HarvesterModeBoth"
    }).Translate();

    internal static string ChoiceLabel(AnimalHarvestMode mode) => (mode switch
    {
        AnimalHarvestMode.Shearing => "RFE_HarvesterModeOnlyShearing",
        AnimalHarvestMode.Milking => "RFE_HarvesterModeOnlyMilking",
        _ => "RFE_HarvesterModeShearingAndMilking"
    }).Translate();

    private static Texture2D ModeIcon(AnimalHarvestMode mode) => mode switch
    {
        AnimalHarvestMode.Shearing => ShearingIcon,
        AnimalHarvestMode.Milking => MilkingIcon,
        _ => BothIcon
    };

    private void UpdateDisplay()
    {
        AnimalHarvestMode current = targets[0].HarvestMode;
        bool uniform = targets.TrueForAll(machine => machine.HarvestMode == current);
        defaultLabel = uniform ? ModeLabel(current) : "RFE_HarvesterModeMixed".Translate();
        icon = uniform ? ModeIcon(current) : BothIcon;
    }

    private void OpenMenu()
    {
        var options = new List<FloatMenuOption>(Modes.Length);
        foreach (AnimalHarvestMode mode in Modes)
        {
            bool current = targets.TrueForAll(machine => machine.HarvestMode == mode);
            options.Add(new FloatMenuOption(ChoiceLabel(mode), () =>
            {
                foreach (var machine in targets)
                    machine.HarvestMode = mode;
                UpdateDisplay();
            }, ModeIcon(mode), Color.white,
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
