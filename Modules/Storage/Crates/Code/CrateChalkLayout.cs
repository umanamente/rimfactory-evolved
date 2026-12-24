using System;

namespace ProjectRimFactory.Storage;

// Lid coordinates in artwork units, with positive Y towards the front lip.
internal readonly struct CrateChalkLayout
{
    internal const float Units = 112f;
    internal readonly int UsedDigits, LimitDigits, Strokes;
    internal readonly float NumberX, NumberY, NumberWidth, NumberHeight;
    internal readonly float MarksX, MarksY;

    internal CrateChalkLayout(int used, int limit, bool large, bool steel, bool narrow)
    {
        UsedDigits = Digits(used);
        LimitDigits = Digits(limit);
        // One stroke per started quarter. Only a full crate gets the fifth, crossing stroke.
        Strokes = used <= 0 || limit <= 0 ? 0 : used >= limit ? 5 : 1 + (int)(4L * (used - 1) / limit);

        // Leave both lower rivets clear on the short steel lid.
        bool shortSteel = steel && !large && !narrow;
        NumberX = shortSteel ? 31 : narrow ? 4 : steel ? 38 : large ? 22 : 41;
        NumberY = narrow ? 11 : large ? 10 : 2.5f;
        NumberHeight = large ? 60 : steel ? 54 : 52;
        float advance = NumberHeight * (large ? steel ? .355f : .333f : .39f);
        float available = narrow ? (steel ? 77 : 66) : steel ? 112 : large ? 104 : 72;
        NumberWidth = Math.Min(available, advance * (UsedDigits + LimitDigits + 1));

        // A rotated 2x1 keeps the writing upright on a much narrower lid.
        MarksX = shortSteel ? -56 : narrow ? -6 : steel ? -61 : -49;
        MarksY = narrow ? -54 : large ? -49 : -14;
    }

    private static int Digits(int n)
    {
        int length = 1;
        while (n >= 10) { length++; n /= 10; }
        return length;
    }
}
