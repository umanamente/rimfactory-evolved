using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

[StaticConstructorOnStartup]
internal static class SignalArt
{
    private static Texture2D Load(string key) => ContentFinder<Texture2D>.Get("RFE/Signals/" + key);

    internal static readonly Texture2D Toggle = Load("Toggle");
    internal static readonly Texture2D Bubble = Load("Bubble");
    internal static readonly Texture2D Rim = Load("Rim");
    internal static readonly Texture2D Strip = Load("Strip");
    internal static readonly Texture2D Light = Load("Light");
    // A storage unit with an order to take it apart.
    internal static readonly Texture2D Pause = Load("Pause");
    internal static readonly Texture2D Unload = Load("Unload");
    internal static readonly Color Attention = new Color32(255, 208, 78, 255);
    private static readonly Texture2D[] Symbols = new Texture2D[(int)MachineIssue.Full + 1];

    static SignalArt()
    {
        foreach (var issue in System.Enum.GetValues<MachineIssue>())
            if (issue is not (MachineIssue.None or MachineIssue.Supply))
                Symbols[(int)issue] = Load(issue.ToString());
        Symbols[(int)MachineIssue.Supply] = Symbols[(int)MachineIssue.Fuel];
    }

    internal static Texture2D Symbol(MachineIssue issue) => Symbols[(int)issue];

    internal static Color Tint(MachineIssue issue, bool icon) => issue switch
    {
        MachineIssue.Seeds when icon => new Color32(173, 243, 85, 255),
        MachineIssue.Ingredients or MachineIssue.Seeds => Attention,
        MachineIssue.Output => new Color32(255, 99, 61, 255),
        MachineIssue.Full => new Color32(255, 51, 94, 255),
        MachineIssue.Fuel or MachineIssue.Supply => new Color32(255, 162, 45, 255),
        MachineIssue.Skill => new Color32(216, 171, 255, 255),
        _ => new Color32(114, 219, 255, 255)
    };
}
