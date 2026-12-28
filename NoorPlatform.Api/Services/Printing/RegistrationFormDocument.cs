using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using NoorPlatform.Core.Services;

namespace NoorPlatform.Api.Services.Printing;

/// <summary>
/// استمارة تسجيل طالب فارغة (صفحة A4 واحدة) تُعبّأ بخط اليد.
/// بيانات المدرسة والصحة تبقى على الورق فقط ولا تُخزَّن في قاعدة البيانات.
/// </summary>
public class RegistrationFormDocument
{
    public required string CenterName { get; init; }
    public string? ContactPhone { get; init; }
    public string? Address { get; init; }

    /// <summary>شروط الالتحاق — نص عام يراجعه المركز ويعتمده.</summary>
    public static readonly string[] Terms =
    [
        "المواظبة على الحضور في موعد الحلقة، وإبلاغ المحفّظ مسبقاً عند الغياب أو التأخر.",
        "المراجعة اليومية في البيت بمتابعة ولي الأمر، وإحضار المصحف ودفتر المتابعة.",
        "احترام المحفّظ والزملاء، والمحافظة على نظافة المكان وممتلكاته.",
        "إبلاغ الإدارة بأي حالة صحية تستدعي عناية خاصة، وبأي تغيير في أرقام الهواتف.",
        "تتواصل الإدارة مع ولي الأمر عند تكرار الغياب أو مخالفة النظام، ولها اتخاذ ما تراه مناسباً."
    ];

    public const string Pledge =
        "أقرّ أنا ولي أمر الطالب/ة المذكور/ة أعلاه بصحة البيانات الواردة في هذه الاستمارة، " +
        "وألتزم بشروط الالتحاق وبمتابعة حفظ ابني/ابنتي ومراجعته في البيت، والتعاون مع إدارة المركز لما فيه مصلحته.";

    public byte[] GeneratePdf()
    {
        ArabicPdfFonts.EnsureRegistered();
        return Document.Create(container => container.Page(page =>
        {
            PrintLayout.Setup(page, marginCm: 1f, fontSize: 9.5f);
            page.Header().Element(c => PrintLayout.Header(c, CenterName, "استمارة تسجيل طالب", "تُكتب الاستمارة بخط واضح",
                $"التاريخ:      /      / {LibyaTime.Today.Year}", "رقم القيد: ..................."));

            page.Content().Column(col =>
            {
                col.Spacing(7);
                Section(col, "البيانات الشخصية للطالب", "يُكتب الاسم رباعياً", body =>
                {
                    Line(body, F("اسم الطالب/ة", 3), F("الجنسية"));
                    Line(body, F("تاريخ الميلاد"), F("مكان الميلاد"), Choice("الجنس", "ذكر", "أنثى"));
                    Line(body, F("هاتف الطالب (إن وجد)"), F("تاريخ الالتحاق"));
                });
                Section(col, "الدراسة ومستوى الحفظ", "تحديد مقدار المحفوظ", body =>
                {
                    Line(body, F("المدرسة / الجهة"), F("الصف الدراسي"));
                    Line(body, Choice("سبق له الحفظ", "نعم", "لا"), F("مقدار المحفوظ (السور / الأجزاء)", 2));
                    Line(body, F("الحلقة المطلوبة"), F("الوقت المناسب"));
                });
                Section(col, "ولي الأمر والسكن", "أرقام هواتف فعّالة", body =>
                {
                    Line(body, F("اسم ولي الأمر", 2), F("صلة القرابة"));
                    Line(body, F("هاتف ولي الأمر"), F("رقم واتساب"));
                    Line(body, F("قريب آخر للتواصل"), F("هاتفه"));
                    Line(body, F("عنوان السكن", 2), F("أقرب نقطة دالة"));
                });
                Section(col, "الحالة الصحية", "بيان أي مرض أو حساسية", body =>
                {
                    Line(body, Choice("الحالة العامة", "سليم", "مرض مزمن"), Choice("النظر", "سليم", "ضعيف"), Choice("السمع", "سليم", "ضعيف"));
                    Line(body, F("ملاحظات صحية"));
                });
                Section(col, "شروط الالتحاق", null, body =>
                {
                    body.Spacing(3);
                    foreach (var term in Terms)
                        body.Item().Row(row =>
                        {
                            row.ConstantItem(12).AlignCenter().Text("•").Bold().FontColor(PrintLayout.Green);
                            row.RelativeItem().Text(term).FontSize(9);
                        });
                });

                col.Item().Border(1).BorderColor(PrintLayout.Green).CornerRadius(4).Padding(8).Column(c =>
                {
                    c.Item().AlignCenter().Text("تعهد ولي الأمر").FontSize(11).Bold().FontColor(PrintLayout.Green);
                    c.Item().PaddingTop(2).Text(Pledge).FontSize(9).Bold();
                    c.Item().PaddingTop(8).Row(row =>
                    {
                        row.RelativeItem(3).Column(s =>
                        {
                            s.Spacing(7);
                            Line(s, F("الاسم"));
                            Line(s, F("التوقيع"));
                            s.Item().Text($"التاريخ:      /      / {LibyaTime.Today.Year}");
                        });
                        row.RelativeItem(2).AlignCenter().AlignMiddle().Width(92).Height(58).Border(1).BorderColor(PrintLayout.Border)
                            .CornerRadius(29).AlignCenter().AlignMiddle().Text("ختم المركز").FontSize(8).FontColor(PrintLayout.Muted);
                        row.RelativeItem(3).Column(s =>
                        {
                            s.Item().AlignCenter().Text("اعتماد إدارة المركز").Bold().FontColor(PrintLayout.Green);
                            s.Item().PaddingTop(28).PaddingHorizontal(20).BorderBottom(0.75f).BorderColor(PrintLayout.Muted);
                        });
                    });
                });
            });

            page.Footer().AlignCenter().Text(string.Join("   •   ",
                    new[] { CenterName, Address, ContactPhone }.Where(s => !string.IsNullOrWhiteSpace(s))))
                .FontSize(8).FontColor(PrintLayout.Muted);
        })).GeneratePdf();
    }

    private record Field(string Label, float Width, string[] Options);
    private static Field F(string label, float width = 1) => new(label, width, []);
    private static Field Choice(string label, params string[] options) => new(label, 1, options);

    private static void Section(ColumnDescriptor col, string title, string? hint, Action<ColumnDescriptor> content)
    {
        col.Item().Border(0.75f).BorderColor(PrintLayout.Green).Column(c =>
        {
            c.Item().Background(PrintLayout.Green).PaddingHorizontal(8).PaddingVertical(2).Row(row =>
            {
                row.RelativeItem().Text(title).FontSize(10).Bold().FontColor(Colors.White);
                if (hint != null) row.AutoItem().AlignMiddle().Text($"* {hint}").FontSize(7.5f).FontColor(Colors.White);
            });
            c.Item().PaddingHorizontal(8).PaddingVertical(8).Column(body =>
            {
                body.Spacing(9);
                content(body);
            });
        });
    }

    private static void Line(ColumnDescriptor col, params Field[] fields)
    {
        col.Item().Row(row =>
        {
            row.Spacing(12);
            foreach (var field in fields)
                row.RelativeItem(field.Width).Row(r =>
                {
                    r.Spacing(4);
                    r.AutoItem().Text($"{field.Label}:").Bold().FontColor(PrintLayout.Green);
                    if (field.Options.Length == 0)
                        r.RelativeItem().BorderBottom(0.75f).BorderColor("#8fa399");
                    else
                        foreach (var option in field.Options)
                        {
                            r.AutoItem().AlignMiddle().Width(9).Height(9).Border(0.75f).BorderColor(PrintLayout.Green);
                            r.AutoItem().Text(option);
                        }
                });
        });
    }
}
