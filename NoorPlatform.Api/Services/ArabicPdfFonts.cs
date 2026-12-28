using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace NoorPlatform.Api.Services;

/// <summary>
/// تسجيل الخطوط العربية لملفات PDF: ‏Cairo للنص (عادي وغامق) و Amiri احتياطاً للرموز الناقصة.
/// </summary>
public static class ArabicPdfFonts
{
    private static bool _registered;
    private static readonly object Lock = new();
    public const string FontFamilyName = "Noor Cairo";
    private const string FallbackFamilyName = "Amiri";

    public static void EnsureRegistered()
    {
        if (_registered) return;
        lock (Lock)
        {
            if (_registered) return;
            Register(FontFamilyName, "Cairo-Regular.ttf");
            Register(FontFamilyName, "Cairo-Bold.ttf");
            Register(FallbackFamilyName, "Amiri-Regular.ttf");
            _registered = true;
        }
    }

    private static void Register(string family, string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", file);
        if (!File.Exists(path)) return;
        using var stream = File.OpenRead(path);
        FontManager.RegisterFontWithCustomName(family, stream);
    }

    public static TextStyle DefaultStyle(float fontSize = 12) =>
        TextStyle.Default
            .FontFamily(FontFamilyName, FallbackFamilyName, "Tahoma", "Arial")
            .FontSize(fontSize)
            .LineHeight(1.35f) // بدلاً من ارتفاع سطر Cairo الأصلي الكبير (1.87)
            .DirectionFromRightToLeft();
}
