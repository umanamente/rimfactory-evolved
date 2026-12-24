using System;
using System.Reflection;

namespace ProjectRimFactory.Common;

internal readonly record struct LegacySeedYield(float First, float Second)
{
    internal static bool OwnsHarvest(bool classic, bool lite) => classic && !lite;

    // Older versions store probabilities in public XML-backed fields on a seed definition.
    internal static bool TryRead(object definition, out LegacySeedYield yield)
    {
        static object Read(object obj, string name) =>
            obj?.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(obj);

        yield = default;
        var config = Read(definition, "seed");
        if (Read(config, "seedFactor") is not float factor ||
            Read(config, "baseChance") is not float first ||
            Read(config, "extraChance") is not float second ||
            !float.IsFinite(factor) || !float.IsFinite(first) || !float.IsFinite(second)) return false;

        if (factor > 0) yield = new(Math.Clamp(first, 0, 1), Math.Clamp(second, 0, 1));
        return true;
    }

    internal int Sample(Func<float> draw)
    {
        if (First <= 0 || draw() >= First) return 0;
        return draw() < Second ? 2 : 1;
    }
}
