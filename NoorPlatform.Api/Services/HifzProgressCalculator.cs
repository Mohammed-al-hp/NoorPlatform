using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;

namespace NoorPlatform.Api.Services;

/// <summary>موضع الطالب الحالي في الحفظ الجديد (أبعد نقطة وصل إليها بالترتيب العكسي).</summary>
/// <param name="SurahNumber">رقم السورة التي وصل إليها.</param>
/// <param name="SurahName">اسمها.</param>
/// <param name="LastVerse">آخر آية حفظها منها.</param>
/// <param name="VerseCount">عدد آيات السورة.</param>
public sealed record HifzPosition(int SurahNumber, string SurahName, int LastVerse, int VerseCount)
{
    /// <summary>أتمّ السورة كاملة — الجلسة القادمة تبدأ بالسورة التي قبلها في المصحف.</summary>
    public bool SurahCompleted => LastVerse >= VerseCount;

    /// <summary>
    /// السورة التي يحفظ فيها الآن (أو التالية إن أتمّ الحالية). null = أتمّ القرآن.
    /// بعد الفاتحة تأتي الناس، ثم السورة التي قبل كل سورة في المصحف، والبقرة آخرها.
    /// </summary>
    public QuranSurah? CurrentSurah => !SurahCompleted
        ? QuranIndex.Surahs[SurahNumber - 1]
        : SurahNumber switch
        {
            1 => QuranIndex.Surahs[^1], // الفاتحة ← الناس
            2 => null,                  // البقرة آخر ما يُحفظ
            _ => QuranIndex.Surahs[SurahNumber - 2]
        };

    /// <summary>وصف مختصر للعرض: «يحفظ الآن سورة النازعات — وصل إلى الآية 18 من 46».</summary>
    public string Describe()
    {
        if (!SurahCompleted)
            return $"سورة {SurahName} — وصل إلى الآية {LastVerse} من {VerseCount}";
        var next = CurrentSurah;
        return next == null
            ? "أتمّ حفظ القرآن الكريم"
            : $"أتمّ سورة {SurahName} — التالية: سورة {next.Name}";
    }
}

/// <summary>
/// حاسبة «المحفوظ» من القرآن — مشتركة بين جميع الـ Controllers.
/// <para>
/// ترتيب الحفظ المعتمد في المراكز (<see cref="OrderRank"/>): يبدأ الطالب بالفاتحة، ثم الناس، الفلق، الإخلاص...
/// صعوداً في المصحف حتى البقرة، وبإتمام البقرة يكون قد أتمّ القرآن (100%). لذلك أبعد موضع وصل إليه الطالب
/// في الحفظ الجديد يعني أنه أتمّ الفاتحة وكل السور التي بعد موضعه في المصحف، حتى لو لم تُسجَّل جلساتها في المنصة
/// (مثل الطالب الذي سُجّلت أولى جلساته في النازعات: محفوظه يشمل الفاتحة وجزء عمّ حتى النازعات).
/// حفظ الفاتحة وحدها هو أول خطوة (سورة واحدة)، لا إتمام القرآن.
/// </para>
/// <para>
/// المحفوظ = الفاتحة + السور بعد سورة الموضع كاملة + الآيات من 1 إلى آخر آية وصل إليها في سورة الموضع.
/// يُقاس بالأجزاء (<see cref="MemorizedJuz"/>): كل جزء بنسبة آياته المحفوظة، والنسبة = الأجزاء ÷ 30.
/// القياس بالأجزاء لا بعدد الآيات لأن آيات جزء عمّ قصيرة وكثيرة (≈9% من الآيات وهو جزء واحد من 30).
/// </para>
/// <para>هذه نسبة «كمّ حفظ من القرآن» وليست مستوى إتقانه؛ الإتقان تقيسه جلسات المراجعة (خريطة الإتقان).</para>
/// <para>مستوى الطالب (مبتدئ/متوسط/متقدم) يُشتق من الأجزاء عبر <see cref="StudentLevels"/>.</para>
/// <para>الجلسة الراسبة («ضعيف ويحتاج مراجعة») لا تُقدّم الموضع لأن الطالب سيعيدها.</para>
/// </summary>
public static class HifzProgressCalculator
{
    public static readonly int TotalQuranVerses = QuranIndex.Surahs.Sum(s => s.VerseCount); // 6214

    /// <summary>عدد آيات كل سورة وما بعدها في المصحف (للحساب السريع).</summary>
    private static readonly int[] VersesFromSurahToEnd = BuildSuffixSums();

    private static int[] BuildSuffixSums()
    {
        var sums = new int[QuranIndex.Surahs.Count + 2];
        for (var n = QuranIndex.Surahs.Count; n >= 1; n--)
            sums[n] = sums[n + 1] + QuranIndex.Surahs[n - 1].VerseCount;
        return sums;
    }

    /// <summary>نسبة المحفوظ من القرآن (0–100) محسوبة بالأجزاء: الأجزاء المحفوظة ÷ 30.</summary>
    public static double Calculate(IEnumerable<HifzRecord> records) =>
        Math.Min(Math.Round(MemorizedJuzRaw(CurrentPosition(records)) / QuranJuz.Count * 100, 1), 100.0);

    /// <summary>مقدار المحفوظ بالأجزاء (0–30) مقرّباً لمنزلة عشرية واحدة — للعرض.</summary>
    public static double MemorizedJuz(IEnumerable<HifzRecord> records) =>
        Math.Round(MemorizedJuzRaw(CurrentPosition(records)), 1);

    /// <summary>مستوى الطالب المحسوب من الأجزاء المحفوظة (بدون تقريب حتى لا يرتفع المستوى قبل أوانه).</summary>
    public static string Level(IEnumerable<HifzRecord> records) =>
        StudentLevels.FromJuz(MemorizedJuzRaw(CurrentPosition(records)));

    /// <summary>
    /// ترتيب السورة في مسار الحفظ: الفاتحة 0، ثم الناس 1، الفلق 2، ... والبقرة 113 (آخر ما يُحفظ).
    /// الرتبة الأكبر = أبعد في الحفظ.
    /// </summary>
    public static int OrderRank(int surahNumber) =>
        surahNumber == 1 ? 0 : QuranIndex.Surahs.Count + 1 - surahNumber;

    private const int FatihaVerses = 7;

    private static double MemorizedJuzRaw(HifzPosition? pos)
    {
        if (pos == null) return 0;
        var last = Math.Min(pos.LastVerse, pos.VerseCount);
        var ranges = new List<(int, int)>
        {
            (QuranJuz.GlobalIndex(pos.SurahNumber, 1), QuranJuz.GlobalIndex(pos.SurahNumber, last))
        };
        if (pos.SurahNumber != 1)
        {
            // تجاوز الفاتحة: هي محفوظة، ومعها كل السور بعد سورة الموضع في المصحف
            ranges.Add((QuranJuz.GlobalIndex(1, 1), QuranJuz.GlobalIndex(1, FatihaVerses)));
            if (pos.SurahNumber < QuranIndex.Surahs.Count)
                ranges.Add((QuranJuz.GlobalIndex(pos.SurahNumber + 1, 1), TotalQuranVerses));
        }
        return QuranJuz.JuzAmount(ranges);
    }

    /// <summary>عدد الآيات المحفوظة بترتيب الحفظ (الفاتحة ثم من الناس صعوداً) حتى الموضع الحالي.</summary>
    public static int MemorizedVerses(IEnumerable<HifzRecord> records)
    {
        var pos = CurrentPosition(records);
        if (pos == null) return 0;
        var last = Math.Min(pos.LastVerse, pos.VerseCount);
        return pos.SurahNumber == 1
            ? last
            : FatihaVerses + VersesFromSurahToEnd[pos.SurahNumber + 1] + last;
    }

    /// <summary>أبعد موضع في الحفظ الجديد بترتيب الحفظ (<see cref="OrderRank"/>)، ثم أكبر آية فيها. null = لا جلسات حفظ ناجحة.</summary>
    public static HifzPosition? CurrentPosition(IEnumerable<HifzRecord> records)
    {
        HifzPosition? best = null;
        foreach (var r in records)
        {
            if (r.Type != RecordType.Memorization) continue;
            if (GradeScale.Parse(r.Evaluation) == SessionGrade.Weak) continue;
            var point = EndPoint(r);
            if (point == null) continue;
            if (best == null ||
                OrderRank(point.SurahNumber) > OrderRank(best.SurahNumber) ||
                (point.SurahNumber == best.SurahNumber && point.LastVerse > best.LastVerse))
                best = point;
        }
        return best;
    }

    /// <summary>
    /// النقطة التي انتهت عندها الجلسة. الجلسة الممتدة عبر سورتين تنتهي في السورة الأبعد في ترتيب الحفظ:
    /// إن كانت هي «إلى سورة» فآخر آية هي رقم النهاية، وإلا فالسورة كاملة.
    /// </summary>
    private static HifzPosition? EndPoint(HifzRecord r)
    {
        var from = QuranIndex.Find(r.SurahName);
        if (from == null) return null;
        var to = QuranIndex.Find(r.ToSurahName) ?? from;
        var hasRange = TryRange(r.Verses, out _, out var endVerse);

        var end = OrderRank(from.Number) >= OrderRank(to.Number) ? from : to;
        int lastVerse;
        if (from.Number == to.Number)
            lastVerse = hasRange ? endVerse : end.VerseCount; // «كاملة» أو نص غير رقمي = السورة كاملة
        else
            lastVerse = end.Number == to.Number && hasRange ? endVerse : end.VerseCount;

        lastVerse = Math.Clamp(lastVerse, 1, end.VerseCount);
        return new HifzPosition(end.Number, end.Name, lastVerse, end.VerseCount);
    }

    private static bool TryRange(string? v, out int from, out int to)
    {
        from = to = 0;
        if (string.IsNullOrWhiteSpace(v)) return false;
        var parts = v.Trim().Split('-');
        if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out from) && int.TryParse(parts[1].Trim(), out to))
            return from > 0 && to > 0;
        if (parts.Length == 1 && int.TryParse(parts[0].Trim(), out from) && from > 0) { to = from; return true; }
        return false;
    }
}
