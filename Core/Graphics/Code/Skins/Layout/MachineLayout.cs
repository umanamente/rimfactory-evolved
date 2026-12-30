using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace ProjectRimFactory.Skins.Layout;

internal sealed class Layer
{
    internal readonly LayerKind Kind;
    // The written text of each property, with the defaults filled in.
    private readonly Dictionary<string, string> texts;
    private readonly Dictionary<string, Linear[]> numbers = new();

    internal Layer(LayerKind kind, Dictionary<string, string> texts)
    {
        Kind = kind;
        this.texts = texts;
        foreach (var p in LayerProperties.For(kind).Where(p => p.Kind == PropertyKind.Numbers))
            numbers[p.Name] = MachineLayout.Numbers(texts[p.Name]);
    }

    internal string this[string property] => texts[property];
    internal Linear[] Numbers(string property) => numbers[property];
    internal bool Has(string property, string name) => MachineLayout.Words(texts[property]).Contains(name);

    internal (byte R, byte G, byte B) Color
    {
        get
        {
            int rgb = int.Parse(texts["color"].AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        }
    }
}

// The content of Machine.xml. An unknown or wrong entry is left out with a message, so that a pack
// for a newer version of the mod still shows everything else.
internal sealed class MachineLayout
{
    internal const string FileName = "Machine.xml";
    // The layers that show at the same time are drawn in this many queues, each above the one before it.
    internal const int MaxLayers = 10;

    internal readonly HashSet<string> Hidden = new();
    internal readonly List<Layer> Layers = new();
    internal readonly List<string> Problems = new();
    // Where the arms of an animal station leave the case, in percent of the picture. Null keeps the places of the mod.
    internal (float Right, float Upper, float Lower)? Sockets { get; private set; }

    private readonly IReadOnlyCollection<string> values;

    // The parts that a pack can hide and the values that it can show, as the machine offers them.
    internal MachineLayout(string xml, IReadOnlyCollection<string> parts, IReadOnlyCollection<string> values)
    {
        this.values = values;
        XElement root;
        try
        {
            root = XDocument.Parse(xml, LoadOptions.SetLineInfo).Root;
        }
        catch (XmlException e)
        {
            Problems.Add(e.Message);
            return;
        }
        foreach (var element in root.Elements())
            switch (element.Name.LocalName)
            {
                case "hide":
                    foreach (string name in Words(element.Value))
                        if (parts.Contains(name)) Hidden.Add(name);
                        else Problem(element, $"this machine has no part \"{name}\" to hide{Known(parts)}");
                    break;
                case "sockets":
                    if (ReadSockets(element.Value) is { } sockets) Sockets = sockets;
                    else Problem(element, "<sockets> needs 3 numbers from 0 to 100: right upper lower");
                    break;
                case "layers":
                    foreach (var layer in element.Elements()) Read(layer);
                    break;
                default:
                    Problem(element, $"<{element.Name.LocalName}> is not known");
                    break;
            }
    }

    private static (float, float, float)? ReadSockets(string text)
    {
        try
        {
            var numbers = Numbers(text);
            return numbers.Length == 3 && numbers.All(n => n.Value == null && n.Base is >= 0 and <= 100)
                ? (numbers[0].Base, numbers[1].Base, numbers[2].Base) : null;
        }
        catch (FormatException) { return null; }
    }

    private void Read(XElement element)
    {
        LayerKind kind = element.Name.LocalName switch { "picture" => LayerKind.Picture, "text" => LayerKind.Text, _ => 0 };
        if (kind == 0)
        {
            Problem(element, $"<{element.Name.LocalName}> is not a kind of layer. Known are picture and text");
            return;
        }
        var properties = LayerProperties.For(kind).ToArray();
        var texts = properties.ToDictionary(p => p.Name, p => p.Default);
        foreach (var child in element.Elements())
        {
            string name = child.Name.LocalName, text = child.Value.Trim();
            var property = Array.Find(properties, p => p.Name == name);
            string problem = property == null ? $"<{name}> is not known{Known(properties.Select(p => p.Name))}" : Check(property, text);
            if (problem == null) texts[name] = text;
            else Problem(child, problem);
        }
        // A layer without its main property would only cover the machine.
        if (Array.Find(properties, p => p.Required && texts[p.Name] == "") is { } missing) Problem(element, $"<{missing.Name}> is missing or wrong");
        else if (kind != LayerKind.Picture || texts["source"] != "" || element.Element("source") == null)
        {
            var layer = new Layer(kind, texts);
            if (Words(texts["side"]).Any(side => Words(texts["when"]).Any(state => Shown(side, state).Count() == MaxLayers)))
                Problem(element, $"up to {MaxLayers} layers can show at the same time");
            else Layers.Add(layer);
        }
    }

    internal IEnumerable<Layer> Shown(string side, string state) => Layers.Where(l => l.Has("side", side) && l.Has("when", state));

    // Returns the reason if the text cannot be used.
    private string Check(LayerProperty property, string text)
    {
        switch (property.Kind)
        {
            case PropertyKind.Numbers:
                try
                {
                    var numbers = Numbers(text);
                    if (numbers.Length != property.Parts.Length)
                        return $"<{property.Name}> needs {property.Parts.Length} numbers: {string.Join(' ', property.Parts)}";
                    foreach (var number in numbers)
                    {
                        if (number.Value != null && Offered(number.Value, k => k is ValueKind.Percent or ValueKind.Motion) is { } unknown) return unknown;
                        if (number.Value == null && (number.Base < property.Min || number.Base > property.Max))
                            return $"<{property.Name}> must be from {property.Min} to {property.Max}";
                    }
                    // The west side mirrors the area, which adds the left edge and the width.
                    return property.Name == "area" && numbers[0].Value != null && numbers[2].Value != null && numbers[0].Value != numbers[2].Value
                        ? "<area> can use only one value for left and width" : null;
                }
                catch (FormatException e) { return $"<{property.Name}>: {e.Message}"; }
            case PropertyKind.Template:
                var used = TextTemplate.ValuesOf(text);
                return used.Length > TextTemplate.MaxValues ? $"a text can hold up to {TextTemplate.MaxValues} values. Use one more text layer"
                    : used.Select(v => Offered(v, k => k is not (ValueKind.Picture or ValueKind.Motion))).FirstOrDefault(p => p != null);
            case PropertyKind.File:
                if (text.StartsWith('{') && text.EndsWith('}') && property.Name == "source")
                    return Offered(text[1..^1], k => k == ValueKind.Picture);
                return text != "" && text == Path.GetFileName(text) && text.IndexOfAny(['\\', ':', '{']) < 0 ? null
                    : $"<{property.Name}> must be the name of a file without a folder";
            case PropertyKind.Color:
                return Regex.IsMatch(text, "^#[0-9a-fA-F]{6}$") ? null : $"<{property.Name}> must look like #ff8800";
            default:
                var words = Words(text);
                var wrong = words.Except(property.Choices).ToArray();
                return words.Length == 0 || property.Kind == PropertyKind.Choice && words.Length > 1 || wrong.Length > 0
                    ? $"<{property.Name}> cannot be \"{text}\"{Known(property.Choices)}" : null;
        }
    }

    private string Offered(string name, Func<ValueKind, bool> fits)
    {
        var known = LayerProperties.Values.Where(v => values.Contains(v.With) && fits(v.Kind)).Select(v => v.Name).ToArray();
        return known.Contains(name) ? null : $"{{{name}}} cannot be used here{Known(known)}";
    }

    private static string Known(IEnumerable<string> names) => names.Any() ? $". Known are {string.Join(", ", names)}" : "";

    private void Problem(XElement element, string text) => Problems.Add($"line {((IXmlLineInfo)element).LineNumber}: {text}");

    internal static string[] Words(string text) => text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

    internal static Linear[] Numbers(string text) => Words(text).Select(Linear.Parse).ToArray();
}
