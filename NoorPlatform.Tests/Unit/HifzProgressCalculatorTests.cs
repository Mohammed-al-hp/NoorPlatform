using FluentAssertions;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using Xunit;

namespace NoorPlatform.Tests.Unit;

/// <summary>«المحفوظ» بالترتيب العكسي: أبعد موضع في الحفظ الجديد يعني إتمام كل ما بعده في المصحف.</summary>
public class HifzProgressCalculatorTests
{
    private static HifzRecord Mem(string surah, string verses, string evaluation = "ممتاز", string? to = null) =>
        new() { Type = RecordType.Memorization, SurahName = surah, ToSurahName = to, Verses = verses, Evaluation = evaluation };

    [Fact]
    public void FirstSessionMidQuran_CountsAllSurahsAfterIt()
    {
        // أول جلسة مسجلة: النازعات 12–18 ← محفوظه: من الناس حتى عبس (80–114) + 18 آية من النازعات
        var pos = HifzProgressCalculator.CurrentPosition(new[] { Mem("النازعات", "12-18") })!;
        pos.SurahName.Should().Be("النازعات");
        pos.LastVerse.Should().Be(18);
        pos.SurahCompleted.Should().BeFalse();
        pos.CurrentSurah!.Name.Should().Be("النازعات");

        // آيات السور 80–114 (عبس إلى الناس) بالعدّ المدني
        HifzProgressCalculator.MemorizedVerses(new[] { Mem("النازعات", "12-18") }).Should().Be(NoorPlatform.Core.Services.QuranIndex.Surahs.Where(s => s.Number >= 80).Sum(s => s.VerseCount) + 18);
    }

    [Fact]
    public void FurthestPoint_IsLowestSurahNumber_ThenHighestVerse()
    {
        var records = new[] { Mem("الناس", "1-6"), Mem("عبس", "1-42"), Mem("النازعات", "1-10"), Mem("النازعات", "11-20") };
        var pos = HifzProgressCalculator.CurrentPosition(records)!;
        pos.SurahNumber.Should().Be(79);
        pos.LastVerse.Should().Be(20);
    }

    [Fact]
    public void CompletedSurah_PointsToTheNextOneTowardAlFatiha()
    {
        var pos = HifzProgressCalculator.CurrentPosition(new[] { Mem("النبأ", "1-40") })!;
        pos.SurahCompleted.Should().BeTrue();
        pos.CurrentSurah!.Name.Should().Be("المرسلات");
        pos.Describe().Should().Contain("المرسلات");
    }

    [Fact]
    public void FailedSessionsAndRevision_DoNotMoveThePosition()
    {
        var records = new[]
        {
            Mem("النبأ", "1-20"),
            Mem("النازعات", "1-10", "ضعيف ويحتاج مراجعة"),
            new HifzRecord { Type = RecordType.Revision, SurahName = "البقرة", Verses = "1-5", Evaluation = "ممتاز" }
        };
        HifzProgressCalculator.CurrentPosition(records)!.SurahName.Should().Be("النبأ");
    }

    [Fact]
    public void NoMemorization_IsZero()
    {
        HifzProgressCalculator.Calculate(Array.Empty<HifzRecord>()).Should().Be(0);
        HifzProgressCalculator.CurrentPosition(Array.Empty<HifzRecord>()).Should().BeNull();
    }

    [Fact]
    public void FullQuran_Is100()
    {
        HifzProgressCalculator.Calculate(new[] { Mem("الفاتحة", "1-7") }).Should().Be(100);
        HifzProgressCalculator.MemorizedJuz(new[] { Mem("الفاتحة", "1-7") }).Should().Be(30);
        HifzProgressCalculator.Level(new[] { Mem("الفاتحة", "1-7") }).Should().Be(StudentLevels.Advanced);
        HifzProgressCalculator.CurrentPosition(new[] { Mem("الفاتحة", "1-7") })!.Describe().Should().Be("أتمّ حفظ القرآن الكريم");
    }

    // ─── الحساب بالأجزاء ───

    [Fact]
    public void JuzBoundaries_Cover6214Verses_InThirtyAscendingParts()
    {
        Enumerable.Range(1, 30).Sum(QuranJuz.VerseCount).Should().Be(6214);
        Enumerable.Range(1, 30).Should().OnlyContain(j => QuranJuz.VerseCount(j) > 0);
        QuranJuz.Starts.Should().HaveCount(30);
    }

    [Fact]
    public void JuzAmma_Complete_IsOneJuz_NotNinePercent()
    {
        // النبأ كاملة = جزء عمّ كاملاً: جزء واحد = 3.3% (بعدد الآيات كانت ≈9%)
        HifzProgressCalculator.MemorizedJuz(new[] { Mem("النبأ", "1-40") }).Should().Be(1);
        HifzProgressCalculator.Calculate(new[] { Mem("النبأ", "1-40") }).Should().Be(3.3);
        HifzProgressCalculator.Level(new[] { Mem("النبأ", "1-40") }).Should().Be(StudentLevels.Beginner);
    }

    [Fact]
    public void HalfOfALastSurahInJuz_CountsAsAFractionOfThatJuz()
    {
        // النبأ 1–20 من 40: جزء عمّ إلا 20 آية ← أقل من جزء كامل (3.3%) وأكثر من 0.9 جزء (3.0%)
        var percent = HifzProgressCalculator.Calculate(new[] { Mem("النبأ", "1-20") });
        percent.Should().BeLessThan(3.3).And.BeGreaterThan(3.0);
    }

    [Fact]
    public void JuzStartingMidSurah_UsesQaloonBoundary()
    {
        // الأحقاف كاملة = بداية الجزء 26 ← الأجزاء 26–30 = 5 أجزاء بالضبط = متوسط
        HifzProgressCalculator.MemorizedJuz(new[] { Mem("الأحقاف", "1-34") }).Should().Be(5);
        HifzProgressCalculator.Level(new[] { Mem("الأحقاف", "1-34") }).Should().Be(StudentLevels.Intermediate);
        // قبل آخر آية من الأحقاف بقليل: لم يكمل 5 أجزاء ← مبتدئ
        HifzProgressCalculator.Level(new[] { Mem("الأحقاف", "1-33") }).Should().Be(StudentLevels.Beginner);
    }

    [Fact]
    public void FifteenJuz_IsAdvanced_FourteenPointSomething_IsIntermediate()
    {
        // الإسراء كاملة = بداية الجزء 15 ← الأجزاء 15–30 = 16 جزءاً
        HifzProgressCalculator.MemorizedJuz(new[] { Mem("الإسراء", "1-110") }).Should().Be(16);
        HifzProgressCalculator.Level(new[] { Mem("الإسراء", "1-110") }).Should().Be(StudentLevels.Advanced);
        // الأنبياء كاملة = بداية الجزء 17 ← 14 جزءاً = متوسط
        HifzProgressCalculator.MemorizedJuz(new[] { Mem("الأنبياء", "1-111") }).Should().Be(14);
        HifzProgressCalculator.Level(new[] { Mem("الأنبياء", "1-111") }).Should().Be(StudentLevels.Intermediate);
    }

    [Theory]
    [InlineData(0, "مبتدئ")]
    [InlineData(4.99, "مبتدئ")]
    [InlineData(5, "متوسط")]
    [InlineData(14.99, "متوسط")]
    [InlineData(15, "متقدم")]
    [InlineData(30, "متقدم")]
    public void LevelThresholds(double juz, string expected) =>
        StudentLevels.FromJuz(juz).Should().Be(expected);
}
