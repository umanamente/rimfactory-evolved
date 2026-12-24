using System;

namespace ProjectRimFactory.Storage;

public static class FuzzySearch
{
    public struct Strength
    {
        public const double Strong = 0.25;
        public const double Normal = 0.50;
        public const double Manual = 0.6;
        public const double Weak = 0.75;
    }

    public static double NormalizedFuzzyStrength(this string source, string target)
    {
        var mandatory = Math.Abs(source.Length - target.Length);
        return (Edits(source, target) - mandatory) / (double)Math.Min(source.Length, target.Length);
    }

    public static double FuzzyStrength(this string source, string target)
    {
        var bound = Math.Max(source.Length, target.Length);
        if (source.Length == target.Length)
            for (var i = 0; i < source.Length; ++i)
                if (source[i] == target[i]) --bound;

        // Identical inputs intentionally produce NaN in this scoring mode.
        return Edits(source, target) / (double)bound;
    }

    // The stock UI needs only a strict Strong match. Extra characters in the longer
    // name are free in the normalized score, so a length difference cannot reject it.
    internal static bool StrongMatch(string name, string query)
    {
        if (name.Length < query.Length) (name, query) = (query, name);
        if (query.Length == 0) return false; // The public score is NaN.

        int budget = (int)Math.Ceiling(query.Length * Strength.Strong) - 1;
        if (budget == 0)
        {
            // With no substitutions allowed, the short string must be a subsequence.
            int from = 0;
            foreach (char ch in query)
            {
                int next = name.IndexOf(ch, from);
                if (next < 0) return false;
                from = next + 1;
            }
            return true;
        }

        // Each missing code unit needs at least one edit beyond the length gap.
        int missing = 0;
        foreach (char ch in query)
            if (!name.Contains(ch) && ++missing > budget) return false;

        return Edits(name, query) <= name.Length - query.Length + budget;
    }

    private static int Edits(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        if (a.Length < b.Length) return Edits(b, a);
        while (!b.IsEmpty && a[0] == b[0])
        {
            a = a[1..];
            b = b[1..];
        }
        while (!b.IsEmpty && a[^1] == b[^1])
        {
            a = a[..^1];
            b = b[..^1];
        }
        if (b.IsEmpty) return a.Length;

        // One row of prefix costs. Keep the overwritten diagonal for the next substitution.
        Span<int> row = b.Length < 256 ? stackalloc int[b.Length + 1] : new int[b.Length + 1];
        for (var i = 0; i < row.Length; i++) row[i] = i;
        foreach (var ch in a)
        {
            var diagonal = row[0]++;
            for (var j = 1; j < row.Length; j++)
            {
                var above = row[j];
                row[j] = ch == b[j - 1] ? diagonal : 1 + Math.Min(diagonal, Math.Min(above, row[j - 1]));
                diagonal = above;
            }
        }
        return row[^1];
    }
}
