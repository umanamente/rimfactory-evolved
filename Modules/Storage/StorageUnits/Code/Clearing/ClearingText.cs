using System.Globalization;
using Verse;

namespace ProjectRimFactory.Storage;

internal static class ClearingText
{
    /// <summary>3,412 in English and in the languages of East Asia, 3 412 elsewhere. The space does not break the line.</summary>
    internal static string Number(int count)
    {
        string text = count.ToString("N0", CultureInfo.InvariantCulture);
        return LanguageDatabase.activeLanguage?.folderName.Split(' ')[0] is "English" or "ChineseSimplified" or
            "ChineseTraditional" or "Korean" or "Japanese" or null ? text : text.Replace(',', '\u00A0');
    }
}
