namespace NoorPlatform.Core.Services;

/// <summary>نقاط طالب في فترة واحدة (شهر)، مفصّلة حسب المصدر.</summary>
public sealed record PeriodPoints(int StudentId, string FullName, int Hifz, int Matn, int Attendance)
{
    public int Total => Hifz + Matn + Attendance;
    public int Recitation => Hifz + Matn;
}

public sealed record RankedStudent(int Rank, PeriodPoints Points);

/// <summary>
/// ترتيب الحلقة في الفترة. عند التساوي في المجموع يتقدّم من نقاطه من الحفظ والمتن أكثر
/// (لأن المنافسة في الأصل على التسميع)، ثم الاسم أبجدياً لثبات العرض.
/// المتساويان تماماً يأخذان الترتيب نفسه.
/// </summary>
public static class CircleRanking
{
    public static IReadOnlyList<RankedStudent> Rank(IEnumerable<PeriodPoints> rows)
    {
        var ordered = rows
            .OrderByDescending(r => r.Total)
            .ThenByDescending(r => r.Recitation)
            .ThenBy(r => r.FullName, StringComparer.Ordinal)
            .ToList();

        var result = new List<RankedStudent>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var rank = i > 0 && SameScore(ordered[i], ordered[i - 1]) ? result[i - 1].Rank : i + 1;
            result.Add(new RankedStudent(rank, ordered[i]));
        }
        return result;
    }

    /// <summary>نجوم الفترة: أصحاب المركز الأول بشرط أن يكون لهم نقاط فعلاً.</summary>
    public static IReadOnlyList<RankedStudent> Stars(IReadOnlyList<RankedStudent> ranked) =>
        ranked.Where(r => r.Rank == 1 && r.Points.Total > 0).ToList();

    private static bool SameScore(PeriodPoints a, PeriodPoints b) =>
        a.Total == b.Total && a.Recitation == b.Recitation;
}
