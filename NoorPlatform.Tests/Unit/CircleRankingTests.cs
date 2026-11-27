using FluentAssertions;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using Xunit;

namespace NoorPlatform.Tests.Unit;

public class CircleRankingTests
{
    [Fact]
    public void Rank_OrdersByTotal_ThenByRecitationPoints()
    {
        var ranks = CircleRanking.Rank(new[]
        {
            new PeriodPoints(1, "أحمد", Hifz: 20, Matn: 0, Attendance: 30),   // 50، منها 20 تسميع
            new PeriodPoints(2, "بلال", Hifz: 40, Matn: 0, Attendance: 10),   // 50، منها 40 تسميع
            new PeriodPoints(3, "خالد", Hifz: 90, Matn: 0, Attendance: 0)
        });

        ranks.Select(r => r.Points.StudentId).Should().Equal(3, 2, 1);
        ranks.Select(r => r.Rank).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Rank_ExactTie_SharesRank_AndBothAreStars()
    {
        var ranks = CircleRanking.Rank(new[]
        {
            new PeriodPoints(1, "أحمد", 50, 0, 10),
            new PeriodPoints(2, "بلال", 50, 0, 10),
            new PeriodPoints(3, "خالد", 10, 0, 0)
        });

        ranks.Select(r => r.Rank).Should().Equal(1, 1, 3);
        CircleRanking.Stars(ranks).Select(s => s.Points.StudentId).Should().BeEquivalentTo(new[] { 1, 2 });
    }

    [Fact]
    public void Stars_NoPointsThisMonth_NoStar()
    {
        var ranks = CircleRanking.Rank(new[] { new PeriodPoints(1, "أحمد", 0, 0, 0) });
        CircleRanking.Stars(ranks).Should().BeEmpty();
    }

    [Theory]
    [InlineData("2026-11-01", "2026-11-01")]
    [InlineData("2026-11-19", "2026-11-01")]
    [InlineData("2026-11-30", "2026-11-01")]
    [InlineData("2026-12-01", "2026-12-01")]
    public void StarMonth_StartsOnTheFirst(string day, string expectedStart)
    {
        StarMonth.StartOf(DateTime.Parse(day)).Should().Be(DateTime.Parse(expectedStart));
    }

    [Fact]
    public void StarMonth_EndIsFirstOfNextMonth_AcrossYear()
    {
        StarMonth.EndOf(new DateTime(2026, 12, 15)).Should().Be(new DateTime(2027, 1, 1));
    }

    [Fact]
    public void ArabicDate_FormatsDayAndMonth()
    {
        ArabicDate.Format(new DateTime(2026, 11, 19)).Should().Be("الخميس 19/11/2026");
        ArabicDate.Month(new DateTime(2026, 11, 19)).Should().Be("نوفمبر 2026");
    }

    [Fact]
    public void NextLesson_FollowsMemorizationDirection()
    {
        int Count(string name) => QuranIndex.Surahs.First(s => s.Name == name).VerseCount;

        // أتمّ سورة الملك فالحفظ الجديد ينتقل إلى السورة التي قبلها
        NextLesson.Suggest("الملك", Count("الملك"), moveForward: false).Should().Be(("التحريم", 1));
        NextLesson.Suggest("الملك", 10, moveForward: false).Should().Be(("الملك", 11));
        // المراجعة التسلسلية تتجه نحو آخر المصحف
        NextLesson.Suggest("الملك", Count("الملك"), moveForward: true).Should().Be(("القلم", 1));
        // الفاتحة أول ما يُحفظ وبعدها الناس، والبقرة آخر الحفظ
        NextLesson.Suggest("الفاتحة", Count("الفاتحة"), moveForward: false).Should().Be(("الناس", 1));
        NextLesson.Suggest("الناس", Count("الناس"), moveForward: false).Should().Be(("الفلق", 1));
        NextLesson.Suggest("البقرة", Count("البقرة"), moveForward: false).Should().Be(("البقرة", Count("البقرة")));
    }

    [Fact]
    public void SessionNotification_IncludesPortionGradePointsAndDate()
    {
        var record = new HifzRecord
        {
            Type = RecordType.Memorization,
            SurahName = "الملك",
            Verses = "1-10",
            Evaluation = "ممتاز",
            PointsAwarded = 50,
            Date = new DateTime(2026, 11, 19, 17, 30, 0)
        };

        var (title, body) = SessionNotificationText.ForHifz("أحمد علي", record);

        title.Should().Contain("أحمد علي");
        body.Should().Be("أحمد علي سمّع حفظاً جديداً: سورة الملك (1-10) • التقدير: ممتاز • +50 نقطة • الخميس 19/11/2026");
    }

    [Fact]
    public void SessionNotification_FailedSession_SaysNoPoints()
    {
        var record = new MatnRecord
        {
            Type = MatnRecordType.Memorization,
            MatnName = "تحفة الأطفال",
            Portion = "1-10",
            Evaluation = "ضعيف ويحتاج مراجعة",
            Date = new DateTime(2026, 11, 19)
        };

        SessionNotificationText.ForMatn("أحمد", record).Body.Should().Contain("لم تُحتسب نقاط");
    }
}
