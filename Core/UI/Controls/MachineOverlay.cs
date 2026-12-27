using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

internal static class MachineOverlay
{
    private static Thing warned;
    private static int warnedFrame;

    /// <summary>Whether the selected machine shows a warning on the map now.</summary>
    internal static bool Warns(Thing machine) => warned == machine && Time.frameCount - warnedFrame <= 1;

    internal static void DrawDelivery(Building machine, MachineIssue input = MachineIssue.None)
    {
        var product = machine.Map.GetComponent<PRFMapComponent>().PendingProduct(machine);
        Draw(machine, input, product != null ? MachineIssue.Output : MachineIssue.None, product: product);
    }

    internal static void Draw(Building machine, MachineIssue input = MachineIssue.None,
        MachineIssue output = MachineIssue.None, Bill order = null, IngredientCount missing = null,
        Thing product = null, int queued = 0, bool outputBlocked = false)
    {
        if ((input == MachineIssue.None && output == MachineIssue.None) ||
            Event.current.type != EventType.Repaint || machine.Faction != Faction.OfPlayer) return;

        var settings = machine.GetComp<CompSignalCallout>();
        var group = SignalPolicy.For(machine.def.defName);
        SignalMode Mode(MachineIssue issue) => settings?.ModeFor(issue) ??
            SignalDefaults.ModeFor(group, issue);
        var inputMode = Mode(input);
        var outputMode = Mode(output);
        if (output == MachineIssue.Full && outputMode == SignalMode.Off && outputBlocked)
        {
            output = MachineIssue.Output;
            outputMode = Mode(output);
        }
        if (inputMode == SignalMode.Off) input = MachineIssue.None;
        if (outputMode == SignalMode.Off) output = MachineIssue.None;
        if (input == MachineIssue.None && output == MachineIssue.None) return;
        if (Find.Selector.SingleSelectedThing == machine) (warned, warnedFrame) = (machine, Time.frameCount);

        var oldColor = GUI.color;
        var panel = SignalPanel.For(machine.def.defName, machine.Rotation.AsInt);
        float cell = Find.CameraDriver.CellSizePixels;
        bool both = input != MachineIssue.None && output != MachineIssue.None;
        long time = System.Environment.TickCount64;
        float inputBrightness = SignalPanel.Brightness(inputMode, time, machine.thingIDNumber);
        float outputBrightness = SignalPanel.Brightness(outputMode, time, machine.thingIDNumber);
        if (panel.Surface != SignalSurface.Callout)
        {
            var center = GenMapUI.LabelDrawPosFor(machine, 0f);
            float x = center.x + panel.X * cell, y = center.y + panel.Y * cell;
            float width = panel.Width * cell, height = panel.Height * cell;
            var surface = panel.Surface;
            if (surface == SignalSurface.Screen)
            {
                // Replace the idle readout instead of drawing over its text or recipe.
                GUI.color = Color.white;
                Widgets.DrawBoxSolid(Centered(x, y, width, height), new Color(.036f, .076f, .097f));
                float side = Mathf.Min(height * .92f, width * (both ? .46f : .89f));
                var left = Centered(x - (both ? width * .235f : 0), y, side, side);
                var right = Centered(x + (both ? width * .235f : 0), y, side, side);
                Render(left, right, surface);
            }
            else
            {
                bool pair = surface is SignalSurface.DualStrip or SignalSurface.DualLight;
                float offset = pair ? width * .5f : both ? width * .25f : 0;
                float span = surface switch
                {
                    SignalSurface.DualLight => height,
                    SignalSurface.DualStrip => Mathf.Min(width * .7f, height * 2),
                    _ => both ? width * .5f : width
                };
                Render(Centered(x - offset, y, span, height), Centered(x + offset, y, span, height), surface);
            }
        }
        if (panel.Surface == SignalSurface.Callout || settings?.Enabled == true)
        {
            var sign = Sign(machine, both);
            float offset = both ? (sign.width + 1f) * .5f : 0;
            Render(new Rect(sign.x - offset, sign.y, sign.width, sign.height),
                new Rect(sign.x + offset, sign.y, sign.width, sign.height), SignalSurface.Callout);
        }
        GUI.color = oldColor;

        void Render(Rect left, Rect right, SignalSurface surface)
        {
            if (input != MachineIssue.None)
                Lamp(left, input, machine, order, missing, null, 0, surface, inputBrightness);
            if (output != MachineIssue.None)
                Lamp(right, output, machine, null, null, product, queued, surface, outputBrightness);
        }
    }

    /// <summary>The place of a sign above a building. With <paramref name="pair"/> there is room for two.</summary>
    internal static Rect Sign(Building machine, bool pair = false)
    {
        // Anchor to occupied cells, independently of sprite overhangs and rotation.
        float cell = Find.CameraDriver.CellSizePixels;
        var bounds = machine.OccupiedRect();
        var origin = GenMapUI.LabelDrawPosFor(new IntVec3(bounds.minX, 0, bounds.maxZ));
        float x = origin.x + (bounds.Width - 1) * cell * .5f;
        float y = origin.y + 1f - cell * .5f;
        float h = Mathf.Min(Mathf.Clamp(cell * .61f, 19f, 38f), bounds.Width * cell * (pair ? .54f : 1f));
        // Keep the small S.A.L. screen and its north-facing pointer unobstructed.
        if (machine is AutoMachineTool.Building_AutoMachineTool) y -= h * .5f + 1f;
        return Centered(x, y, h * (38f / 44f), h);
    }

    internal static void DrawSign(Rect rect, Texture2D symbol, Color color, float brightness)
    {
        var dim = color * brightness;
        dim.a = 1;
        GUI.color = new Color(1f, 1f, 1f, .65f + .35f * brightness);
        GUI.DrawTexture(rect, SignalArt.Bubble);
        GUI.color = dim;
        GUI.DrawTexture(rect, SignalArt.Rim);
        var side = rect.height * .53f;
        GUI.DrawTexture(Centered(rect.center.x, rect.y + rect.height * .42f, side, side), symbol);
        GUI.color = Color.white;
    }

    private static Rect Centered(float x, float y, float width, float height)
        => new(x - width * .5f, y - height * .5f, width, height);

    private static void Lamp(Rect rect, MachineIssue issue, Building machine, Bill order,
        IngredientCount missing, Thing product, int queued, SignalSurface surface, float brightness)
    {
        bool callout = surface == SignalSurface.Callout;
        var color = SignalArt.Tint(issue, callout);
        if (callout) DrawSign(rect, SignalArt.Symbol(issue), color, brightness);
        else
        {
            var dim = color * brightness;
            dim.a = 1;
            GUI.color = dim;
            var texture = surface switch
            {
                SignalSurface.Screen => SignalArt.Symbol(issue),
                SignalSurface.DualLight or SignalSurface.Light => SignalArt.Light,
                _ => SignalArt.Strip
            };
            GUI.DrawTexture(rect, texture);
        }
        GUI.color = Color.white;
        if (!Mouse.IsOver(rect)) return;
        string tip = machine.LabelCap.ToString().Colorize(ColoredText.TipSectionTitleColor);
        if (order != null) tip += "\n" + order.LabelCap;
        if (missing != null) tip += "\n" + "RFE.Signal.Need".Translate(missing.filter.Summary.CapitalizeFirst());
        if (issue == MachineIssue.Fuel && machine.GetComp<CompRefuelable>() is { } fuel)
            tip += "\n" + "RFE.Signal.Need".Translate(fuel.Props.fuelFilter.Summary.CapitalizeFirst());
        if (product != null) tip += "\n" + product.LabelCap;
        if (queued > 1) tip += "\n" + "RFE.Signal.Queue".Translate(queued);
        var key = issue == MachineIssue.Link && machine is AutoMachineTool.Building_BeltConveyorUGConnector connector
            ? connector.DisconnectionKey : "RFE.Signal." + issue;
        tip += "\n\n" + key.Translate();
        TooltipHandler.TipRegion(rect, tip);
    }
}
