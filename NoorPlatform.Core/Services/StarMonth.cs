namespace NoorPlatform.Core.Services;

/// <summary>
/// فترة «نجم الشهر»: من اليوم الأول في الشهر حتى آخر يوم فيه، بتوقيت ليبيا مثل بقية السجلات.
/// المنافسة شهرية حتى يبدأ الجميع كل شهر من الصفر، فلا يُظلم الطالب الجديد أمام نقاط القدامى المتراكمة.
/// </summary>
public static class StarMonth
{
    public static DateTime StartOf(DateTime day) => new(day.Year, day.Month, 1);

    public static DateTime Current => StartOf(LibyaTime.Today);
    public static DateTime Previous => Current.AddMonths(-1);

    /// <summary>نهاية الشهر (حصرية): اليوم الأول من الشهر التالي.</summary>
    public static DateTime EndOf(DateTime monthStart) => StartOf(monthStart).AddMonths(1);
}

public static class ArabicDate
{
    private static readonly string[] Days = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];
    private static readonly string[] Months =
        ["يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"];

    public static string DayName(DateTime d) => Days[(int)d.DayOfWeek];

    /// <summary>مثال: «الخميس 19/11/2026».</summary>
    public static string Format(DateTime d) => $"{DayName(d)} {d:dd/MM/yyyy}";

    /// <summary>مثال: «نوفمبر 2026».</summary>
    public static string Month(DateTime d) => $"{Months[d.Month - 1]} {d:yyyy}";
}
