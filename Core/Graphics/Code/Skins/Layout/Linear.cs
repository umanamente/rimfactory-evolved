using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ProjectRimFactory.Skins.Layout;

// A number of Machine.xml: Base + Factor * the value in braces. The shader computes it, so it must stay linear.
internal readonly record struct Linear(float Base, float Factor = 0, string Value = null)
{
    private const string Atom = @"(?:\d+\.?\d*|\.\d+|\{\w+\})";
    private static readonly Regex Term = new(@"\G([+-]?)(" + Atom + "(?:[*/]" + Atom + ")*)", RegexOptions.CultureInvariant);

    internal static Linear Parse(string text)
    {
        float sum = 0, slope = 0;
        string value = null;
        int at = 0;
        while (at < text.Length)
        {
            var term = Term.Match(text, at);
            if (!term.Success || at > 0 && term.Groups[1].Length == 0) throw new FormatException($"\"{text}\" is not a number");
            float factor = term.Groups[1].Value == "-" ? -1 : 1;
            bool live = false, divide = false;
            foreach (string atom in Regex.Split(term.Groups[2].Value, "([*/])"))
            {
                if (atom is "*" or "/") divide = atom == "/";
                else if (atom[0] == '{')
                {
                    string name = atom[1..^1];
                    if (live || divide || value != null && value != name)
                        throw new FormatException($"\"{text}\" is too complex. Use one value, for example {{{name}}}*0.5+10");
                    (live, value) = (true, name);
                }
                else
                {
                    float number = float.Parse(atom, CultureInfo.InvariantCulture);
                    factor = divide ? factor / number : factor * number;
                }
            }
            if (live) slope += factor;
            else sum += factor;
            at += term.Length;
        }
        if (at == 0 || !float.IsFinite(sum) || !float.IsFinite(slope)) throw new FormatException($"\"{text}\" is not a number");
        return new Linear(sum, slope, value);
    }

    internal float At(float value) => Base + Factor * value;
}
