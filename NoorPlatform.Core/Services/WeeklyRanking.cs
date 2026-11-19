namespace NoorPlatform.Core.Services;

/// <summary>نقاط طالب في أسبوع واحد، مفصّلة حسب المصدر.</summary>
public sealed record WeeklyPoints(int StudentId, string FullName, int Hifz, int Matn, int Attendance)
{
    public int Total => Hifz + Matn + Attendance;
}

public sealed record WeeklyRank(int Rank, WeeklyPoints Points);

/// <summary>
/// ترتيب الحلقة الأسبوعي. عند التساوي في المجموع يتقدّم من نقاطه من الحفظ والمتن أكثر
/// (لأن المنافسة في الأصل على التسميع)، ثم الاسم أبجدياً لثبات العرض.
/// المتساويان تماماً يأخذان الترتيب نفسه.
/// </summary>
public static class WeeklyRanking
{
    public static IReadOnlyList<WeeklyRank> Rank(IEnumerable<WeeklyPoints> rows)
    {
        var ordered = rows
            .OrderByDescending(r => r.Total)
            .ThenByDescending(r => r.Hifz + r.Matn)
            .ThenBy(r => r.FullName, StringComparer.Ordinal)
            .ToList();

        var result = new List<WeeklyRank>(ordered.Count);
        for (var i = 0; i < ordered.Count; i++)
        {
            var rank = i > 0 && SameScore(ordered[i], ordered[i - 1]) ? result[i - 1].Rank : i + 1;
            result.Add(new WeeklyRank(rank, ordered[i]));
        }
        return result;
    }

    /// <summary>نجوم الأسبوع: أصحاب المركز الأول بشرط أن يكون لهم نقاط فعلاً.</summary>
    public static IReadOnlyList<WeeklyRank> Stars(IReadOnlyList<WeeklyRank> ranked) =>
        ranked.Where(r => r.Rank == 1 && r.Points.Total > 0).ToList();

    private static bool SameScore(WeeklyPoints a, WeeklyPoints b) =>
        a.Total == b.Total && a.Hifz + a.Matn == b.Hifz + b.Matn;
}
