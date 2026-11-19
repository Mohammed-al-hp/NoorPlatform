namespace NoorPlatform.Core.Entities;

/// <summary>
/// مكافأة نجم الحلقة الأسبوعي. النجم نفسه يُحسب من نقاط الأسبوع ولا يُخزَّن؛
/// يُخزَّن فقط ما لا يمكن اشتقاقه: أن المحفّظ سلّم المكافأة، وما هي.
/// </summary>
public class WeeklyStarAward
{
    public int Id { get; set; }

    public int CircleId { get; set; }
    public Circle Circle { get; set; } = null!;

    /// <summary>أول يوم في الأسبوع (السبت) بتوقيت ليبيا.</summary>
    public DateTime WeekStart { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int WeekPoints { get; set; }
    public string Reward { get; set; } = string.Empty;

    public int AwardedByUserId { get; set; }
    public User AwardedByUser { get; set; } = null!;
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
}
