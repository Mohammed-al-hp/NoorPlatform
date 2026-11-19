using FluentAssertions;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using Xunit;

namespace NoorPlatform.Tests.Unit;

public class WeeklyRankingTests
{
    [Fact]
    public void Rank_OrdersByTotal_ThenByRecitationPoints()
    {
        var ranks = WeeklyRanking.Rank(new[]
        {
            new WeeklyPoints(1, "أحمد", Hifz: 20, Matn: 0, Attendance: 30),   // 50، منها 20 تسميع
            new WeeklyPoints(2, "بلال", Hifz: 40, Matn: 0, Attendance: 10),   // 50، منها 40 تسميع
            new WeeklyPoints(3, "خالد", Hifz: 90, Matn: 0, Attendance: 0)
        });

        ranks.Select(r => r.Points.StudentId).Should().Equal(3, 2, 1);
        ranks.Select(r => r.Rank).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Rank_ExactTie_SharesRank_AndBothAreStars()
    {
        var ranks = WeeklyRanking.Rank(new[]
        {
            new WeeklyPoints(1, "أحمد", 50, 0, 10),
            new WeeklyPoints(2, "بلال", 50, 0, 10),
            new WeeklyPoints(3, "خالد", 10, 0, 0)
        });

        ranks.Select(r => r.Rank).Should().Equal(1, 1, 3);
        WeeklyRanking.Stars(ranks).Select(s => s.Points.StudentId).Should().BeEquivalentTo(new[] { 1, 2 });
    }

    [Fact]
    public void Stars_NoPointsThisWeek_NoStar()
    {
        var ranks = WeeklyRanking.Rank(new[] { new WeeklyPoints(1, "أحمد", 0, 0, 0) });
        WeeklyRanking.Stars(ranks).Should().BeEmpty();
    }

    [Theory]
    [InlineData("2026-11-14", "2026-11-14")] // السبت
    [InlineData("2026-11-19", "2026-11-14")] // الخميس
    [InlineData("2026-11-20", "2026-11-14")] // الجمعة آخر الأسبوع
    [InlineData("2026-11-21", "2026-11-21")] // السبت التالي
    public void StudyWeek_StartsOnSaturday(string day, string expectedStart)
    {
        StudyWeek.StartOf(DateTime.Parse(day)).Should().Be(DateTime.Parse(expectedStart));
    }

    [Fact]
    public void ArabicDate_FormatsDayNameAndDate()
    {
        ArabicDate.Format(new DateTime(2026, 11, 19)).Should().Be("الخميس 19/11/2026");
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
        // لا شيء قبل الفاتحة
        NextLesson.Suggest("الفاتحة", Count("الفاتحة"), moveForward: false).Should().Be(("الفاتحة", Count("الفاتحة")));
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
