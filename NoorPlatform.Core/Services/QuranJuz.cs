namespace NoorPlatform.Core.Services;

/// <summary>
/// حدود الأجزاء الثلاثين بالعدّ المدني الأول (رواية قالون — نفس ترقيم <see cref="QuranIndex"/>).
/// <para>
/// كل بداية جزء في وسط سورة مطابقة لعلامة ۞ في نص مجمع الملك فهد المضمّن (wwwroot/data/quran-qaloun.json)،
/// ولذلك تختلف أرقام بعضها عن عدّ حفص (مثل الجزء 2: البقرة 141 بدل 142، والجزء 20: النمل 58 بدل 56).
/// </para>
/// </summary>
public static class QuranJuz
{
    public const int Count = 30;

    /// <summary>بداية كل جزء (رقم السورة، رقم الآية) — العنصر 0 هو الجزء الأول.</summary>
    public static readonly IReadOnlyList<(int Surah, int Verse)> Starts = new (int, int)[]
    {
        (1, 1),    // 1  الفاتحة
        (2, 141),  // 2  سيقول السفهاء
        (2, 251),  // 3  تلك الرسل
        (3, 91),   // 4  لن تنالوا البر
        (4, 24),   // 5  والمحصنات
        (4, 147),  // 6  لا يحب الله الجهر
        (5, 84),   // 7  لتجدن أشد الناس
        (6, 112),  // 8  ولو أننا نزلنا
        (7, 87),   // 9  قال الملأ الذين استكبروا
        (8, 41),   // 10 واعلموا أنما غنمتم
        (9, 94),   // 11 إنما السبيل
        (11, 6),   // 12 وما من دابة
        (12, 53),  // 13 وما أبرئ نفسي
        (15, 1),   // 14 الحجر
        (17, 1),   // 15 الإسراء
        (18, 74),  // 16 قال ألم أقل لك
        (21, 1),   // 17 الأنبياء
        (23, 1),   // 18 المؤمنون
        (25, 21),  // 19 وقال الذين لا يرجون
        (27, 58),  // 20 فما كان جواب قومه
        (29, 46),  // 21 ولا تجادلوا
        (33, 31),  // 22 ومن يقنت
        (36, 27),  // 23 وما أنزلنا على قومه
        (39, 31),  // 24 فمن أظلم
        (41, 46),  // 25 إليه يرد علم الساعة
        (46, 1),   // 26 الأحقاف
        (51, 31),  // 27 قال فما خطبكم
        (58, 1),   // 28 المجادلة
        (67, 1),   // 29 الملك
        (78, 1),   // 30 النبأ
    };

    /// <summary>عدد الآيات قبل كل سورة (للتحويل إلى ترقيم متصل من 1 إلى 6214).</summary>
    private static readonly int[] VersesBeforeSurah = BuildPrefix();

    /// <summary>الترقيم المتصل لأول آية في كل جزء، مع عنصر أخير = 6215 (نهاية المصحف).</summary>
    private static readonly int[] JuzStartIndex = Starts.Select(s => GlobalIndex(s.Surah, s.Verse))
        .Append(VersesBeforeSurah[^1] + 1).ToArray();

    private static int[] BuildPrefix()
    {
        var prefix = new int[QuranIndex.Surahs.Count + 1];
        for (var i = 0; i < QuranIndex.Surahs.Count; i++)
            prefix[i + 1] = prefix[i] + QuranIndex.Surahs[i].VerseCount;
        return prefix;
    }

    /// <summary>رقم الآية في الترقيم المتصل للمصحف (1 = أول الفاتحة، 6214 = آخر الناس).</summary>
    public static int GlobalIndex(int surah, int verse) => VersesBeforeSurah[surah - 1] + verse;

    /// <summary>عدد آيات الجزء (1–30).</summary>
    public static int VerseCount(int juz) => JuzStartIndex[juz] - JuzStartIndex[juz - 1];

    /// <summary>
    /// مقدار المحفوظ بالأجزاء لمجموعة آيات متصلة الترقيم [from, to] — كل جزء يُحسب بنسبة آياته المحفوظة،
    /// فالجزء المكتمل = 1 والجزء نصف المحفوظ = 0.5 تقريباً.
    /// </summary>
    public static double JuzAmount(IEnumerable<(int From, int To)> ranges)
    {
        var list = ranges.Where(r => r.To >= r.From).ToList();
        double total = 0;
        for (var j = 1; j <= Count; j++)
        {
            int lo = JuzStartIndex[j - 1], hi = JuzStartIndex[j] - 1;
            var covered = list.Sum(r => Math.Max(0, Math.Min(hi, r.To) - Math.Max(lo, r.From) + 1));
            total += (double)covered / (hi - lo + 1);
        }
        return total;
    }
}
