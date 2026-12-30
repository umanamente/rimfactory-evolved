using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Skins.Layout;

internal enum PropertyKind { File, Template, Numbers, Color, Choice, Names }

internal enum LayerKind { Picture = 1, Text = 2, Any = Picture | Text }

// One setting of a layer in Machine.xml. A released property keeps its name, meaning and default.
internal sealed record LayerProperty(string Name, LayerKind Kinds, PropertyKind Kind, string Default, string Help)
{
    internal string[] Choices { get; init; } = [];
    internal string[] Parts { get; init; } = [""];
    internal float Min { get; init; }
    internal float Max { get; init; } = 100;
    internal bool Required { get; init; }
}

// A motion is a percent value that runs by itself while the machine works.
internal enum ValueKind { Percent, Seconds, Amount, Picture, Motion }

internal sealed record LayerValue(string Name, ValueKind Kind, string Help)
{
    // A machine that offers this value offers the motion too.
    internal string With { get; init; } = Name;
}

// The only description of the format. Reading, checking, the editor and the guide use these tables.
internal static class LayerProperties
{
    internal static readonly string[] States = ["idle", "working", "problem", "broken", "off"];

    internal static readonly LayerValue[] Values =
    [
        new("progress", ValueKind.Percent, "How much of the current job is done, 0 to 100."),
        new("timeleft", ValueKind.Seconds, "Seconds until the job is done, at the normal speed of the game."),
        new("charge", ValueKind.Percent, "How full the battery is, 0 to 100."),
        new("stored", ValueKind.Amount, "Energy in the battery, in watt days."),
        new("capacity", ValueKind.Amount, "Energy that a full battery holds, in watt days."),
        new("product", ValueKind.Picture, "The picture of the item that the machine makes."),
        new("turn", ValueKind.Motion, "Rises from 0 to 100 in each second of work and starts again. {turn}*3.6 is one turn per second.") { With = "progress" },
        new("swing", ValueKind.Motion, "Goes from 0 to 100 and back in each two seconds of work.") { With = "progress" }
    ];

    internal static readonly LayerProperty[] All =
    [
        new("source", LayerKind.Picture, PropertyKind.File, "",
            "A PNG file next to Machine.xml, or a picture of the game such as {product}. Without it the layer is a plain rectangle."),
        new("text", LayerKind.Text, PropertyKind.Template, "", "The text. It may hold up to two values, for example {progress}%.") { Required = true },
        new("area", LayerKind.Any, PropertyKind.Numbers, "0 0 100 100",
            "Position and size in percent of the machine picture. Values are possible, for example 20 80 {progress}*0.6 5.")
            { Parts = ["left", "top", "width", "height"], Min = -100, Max = 200 },
        new("rotate", LayerKind.Any, PropertyKind.Numbers, "0", "Clockwise turn in degrees around the middle of the area.")
            { Min = -36000, Max = 36000 },
        new("fit", LayerKind.Picture, PropertyKind.Choice, "contain", "How the picture fills the area: contain keeps its proportions, stretch does not. trim is contain without the empty edge of the picture of an item.")
            { Choices = ["contain", "stretch", "trim"] },
        new("visible", LayerKind.Picture, PropertyKind.Numbers, "0 0 100 100",
            "The visible part of the area in percent. 0 0 {progress} 100 makes a bar that grows to the right.")
            { Parts = ["left", "top", "width", "height"], Min = -100, Max = 200 },
        new("mask", LayerKind.Picture, PropertyKind.File, "",
            "A PNG file in shades of gray for a shape that fills up. Dark parts appear first, white parts last."),
        new("reveal", LayerKind.Picture, PropertyKind.Numbers, "100", "How much of the mask is shown, 0 to 100, for example {progress}."),
        new("font", LayerKind.Text, PropertyKind.File, "Rubik", "The name of a supplied font or of a font file in the Fonts folder of the pack."),
        new("align", LayerKind.Text, PropertyKind.Choice, "center", "Where a text that is shorter than the area stands.")
            { Choices = ["left", "center", "right"] },
        new("color", LayerKind.Any, PropertyKind.Color, "#ffffff", "The color of a text or rectangle. A picture is tinted with it."),
        new("opacity", LayerKind.Any, PropertyKind.Numbers, "100", "0 is invisible, 100 is solid."),
        new("when", LayerKind.Any, PropertyKind.Names, "idle working problem", "The states of the machine in which the layer is shown.")
            { Choices = States },
        new("side", LayerKind.Any, PropertyKind.Names, "north east south",
            "The sides of the machine on which the layer is shown. The west side mirrors the position of the east side.")
            { Choices = ["north", "east", "south"] }
    ];

    internal static IEnumerable<LayerProperty> For(LayerKind kind) => All.Where(p => (p.Kinds & kind) != 0);

    internal static LayerValue Value(string name) => Values.FirstOrDefault(v => v.Name == name);
}
