namespace NoorPlatform.Core.Services;

/// <summary>
/// موضع بداية الجلسة القادمة من آخر جلسة مسجّلة. الحفظ الجديد يتحرك نحو أول المصحف (من الناس إلى الفاتحة)،
/// والمراجعة التسلسلية نحو آخره، وعند إتمام السورة ينتقل لأول آية في السورة التالية بنفس الاتجاه.
/// </summary>
public static class NextLesson
{
    public static (string SurahName, int NextVerse) Suggest(string currentSurah, int lastVerse, bool moveForward)
    {
        var idx = -1;
        for (var i = 0; i < QuranIndex.Surahs.Count && idx < 0; i++)
            if (QuranIndex.Surahs[i].Name == currentSurah) idx = i;
        if (idx < 0)
            return (currentSurah, lastVerse + 1);

        if (lastVerse < QuranIndex.Surahs[idx].VerseCount)
            return (currentSurah, lastVerse + 1);

        // الحفظ الجديد (moveForward = false): الفاتحة ← الناس ← الفلق ... ← البقرة (آخر ما يُحفظ)
        if (!moveForward)
        {
            if (idx == 0) return (QuranIndex.Surahs[^1].Name, 1);
            if (idx == 1) return (currentSurah, lastVerse);
        }
        var nextIdx = moveForward ? idx + 1 : idx - 1;
        return nextIdx >= 0 && nextIdx < QuranIndex.Surahs.Count
            ? (QuranIndex.Surahs[nextIdx].Name, 1)
            : (currentSurah, lastVerse); // لا شيء بعدها في هذا الاتجاه (الناس للأمام، الفاتحة للخلف)
    }

    /// <summary>آخر آية في نص النطاق: «17-30» ← 30، و«20» ← 20.</summary>
    public static int LastVerse(string? verses)
    {
        if (string.IsNullOrWhiteSpace(verses)) return 0;
        var parts = verses.Trim().Split('-');
        if (parts.Length == 2 && int.TryParse(parts[1].Trim(), out var to))
            return to;
        return int.TryParse(verses.Trim(), out var single) ? single : 0;
    }
}
