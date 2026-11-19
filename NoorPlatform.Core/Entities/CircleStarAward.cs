namespace NoorPlatform.Core.Entities;

/// <summary>
/// مكافأة «نجم الشهر» في الحلقة. النجم نفسه يُحسب من نقاط الشهر ولا يُخزَّن؛
/// يُخزَّن فقط ما لا يمكن اشتقاقه: أن المحفّظ سلّم المكافأة، وما هي.
/// </summary>
public class CircleStarAward
{
    public int Id { get; set; }

    public int CircleId { get; set; }
    public Circle Circle { get; set; } = null!;

    /// <summary>اليوم الأول من الشهر المكرَّم.</summary>
    public DateTime MonthStart { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    /// <summary>نقاط الطالب في ذلك الشهر وقت التكريم (للسجل).</summary>
    public int Points { get; set; }
    public string Reward { get; set; } = string.Empty;

    public int AwardedByUserId { get; set; }
    public User AwardedByUser { get; set; } = null!;
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
}
