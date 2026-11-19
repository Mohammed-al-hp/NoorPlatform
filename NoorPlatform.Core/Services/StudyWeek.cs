namespace NoorPlatform.Core.Services;

/// <summary>
/// أسبوع الحلقة يبدأ السبت (بداية أسبوع الدراسة في ليبيا) وينتهي الجمعة.
/// كل التواريخ بتوقيت ليبيا، مثل بقية السجلات.
/// </summary>
public static class StudyWeek
{
    public static DateTime StartOf(DateTime day)
    {
        var d = day.Date;
        var offset = ((int)d.DayOfWeek - (int)DayOfWeek.Saturday + 7) % 7;
        return d.AddDays(-offset);
    }

    public static DateTime Current => StartOf(LibyaTime.Today);
    public static DateTime Previous => Current.AddDays(-7);

    /// <summary>نهاية الأسبوع (حصرية): السبت التالي.</summary>
    public static DateTime EndOf(DateTime weekStart) => weekStart.Date.AddDays(7);
}

public static class ArabicDate
{
    private static readonly string[] Days = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];

    public static string DayName(DateTime d) => Days[(int)d.DayOfWeek];

    /// <summary>مثال: «الأربعاء 19/11/2026».</summary>
    public static string Format(DateTime d) => $"{DayName(d)} {d:dd/MM/yyyy}";

    /// <summary>مثال: «من السبت 15/11 إلى الجمعة 21/11».</summary>
    public static string WeekRange(DateTime weekStart) =>
        $"من السبت {weekStart:dd/MM} إلى الجمعة {weekStart.AddDays(6):dd/MM}";
}
