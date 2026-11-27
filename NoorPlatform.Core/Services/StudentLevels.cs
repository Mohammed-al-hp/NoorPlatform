namespace NoorPlatform.Core.Services;

/// <summary>
/// مستوى الطالب يحسبه النظام من مقدار المحفوظ بالأجزاء — لا يُدخَل يدوياً.
/// <list type="bullet">
/// <item>مبتدئ: أقل من 5 أجزاء</item>
/// <item>متوسط: من 5 إلى أقل من 15 جزءاً</item>
/// <item>متقدم: 15 جزءاً فأكثر</item>
/// </list>
/// </summary>
public static class StudentLevels
{
    public const string Beginner = "مبتدئ";
    public const string Intermediate = "متوسط";
    public const string Advanced = "متقدم";

    /// <summary>أقل عدد أجزاء لمستوى «متوسط».</summary>
    public const double IntermediateFromJuz = 5;

    /// <summary>أقل عدد أجزاء لمستوى «متقدم».</summary>
    public const double AdvancedFromJuz = 15;

    /// <summary>هامش صغير حتى لا يُخسر الجزء المكتمل بسبب تقريب الكسور العشرية.</summary>
    private const double Epsilon = 1e-9;

    public static string FromJuz(double memorizedJuz) =>
        memorizedJuz + Epsilon >= AdvancedFromJuz ? Advanced
        : memorizedJuz + Epsilon >= IntermediateFromJuz ? Intermediate
        : Beginner;
}
