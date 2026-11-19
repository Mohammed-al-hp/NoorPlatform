using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;

namespace NoorPlatform.Api.Services;

/// <summary>
/// نص إشعار جلسة التسميع لولي الأمر والطالب: من سمّع، ماذا سمّع، بأي تقدير، كم نقطة، ومتى.
/// مثال: «أحمد سمّع حفظاً جديداً: سورة الملك (1-10) • التقدير: ممتاز • +50 نقطة • الأربعاء 19/11/2026».
/// </summary>
public static class SessionNotificationText
{
    public static (string Title, string Body) ForHifz(string studentName, HifzRecord record)
    {
        var isRevision = record.Type == RecordType.Revision;
        var portion = string.IsNullOrWhiteSpace(record.ToSurahName) || record.ToSurahName == record.SurahName
            ? $"سورة {record.SurahName}"
            : $"من سورة {record.SurahName} إلى سورة {record.ToSurahName}";
        if (!string.IsNullOrWhiteSpace(record.Verses))
            portion += $" ({record.Verses})";

        var title = isRevision ? $"🔁 {studentName} راجع اليوم" : $"📖 {studentName} سمّع حفظاً جديداً";
        var action = isRevision ? "راجع" : "سمّع حفظاً جديداً:";
        return (title, Compose($"{studentName} {action} {portion}", record.Evaluation, record.PointsAwarded, record.Date));
    }

    public static (string Title, string Body) ForMatn(string studentName, MatnRecord record)
    {
        var isRevision = record.Type == MatnRecordType.Revision;
        var portion = string.IsNullOrWhiteSpace(record.Portion) ? record.MatnName : $"{record.MatnName} ({record.Portion})";
        var title = isRevision ? $"📜 {studentName} راجع المتن" : $"📜 {studentName} سمّع من المتن";
        var action = isRevision ? "راجع متن" : "سمّع من متن";
        return (title, Compose($"{studentName} {action} {portion}", record.Evaluation, record.PointsAwarded, record.Date));
    }

    private static string Compose(string what, string? evaluation, int points, DateTime date)
    {
        var parts = new List<string> { what };
        if (!string.IsNullOrWhiteSpace(evaluation))
            parts.Add($"التقدير: {evaluation}");
        parts.Add(points > 0 ? $"+{points} نقطة" : "لم تُحتسب نقاط (يحتاج إعادة)");
        parts.Add(ArabicDate.Format(date));
        return string.Join(" • ", parts);
    }
}
