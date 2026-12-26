using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NoorPlatform.Api.Services;

/// <summary>
/// تعريب أخطاء التحقق التلقائية (حقل إلزامي ناقص، صيغة خاطئة...) التي يولّدها ASP.NET بالإنجليزية
/// قبل أن يصل الطلب إلى المتحكم، مع ذكر الحقل المسبب.
/// </summary>
public static class ArabicValidationErrors
{
    private static readonly Dictionary<string, string> FieldLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FullName"] = "الاسم الثلاثي", ["Name"] = "الاسم", ["Title"] = "العنوان",
        ["Phone"] = "رقم الهاتف", ["StudentPhone"] = "رقم هاتف الطالب", ["ContactPhone"] = "رقم التواصل",
        ["ParentPhone"] = "رقم هاتف ولي الأمر", ["GuardianName"] = "اسم ولي الأمر", ["ParentName"] = "اسم ولي الأمر",
        ["GuardianRelationship"] = "صلة القرابة", ["ParentId"] = "ولي الأمر",
        ["DateOfBirth"] = "تاريخ الميلاد", ["BirthDate"] = "تاريخ الميلاد", ["RegistrationDate"] = "تاريخ التسجيل",
        ["Residence"] = "السكن", ["Address"] = "العنوان", ["Age"] = "العمر", ["Qualification"] = "المؤهل",
        ["AverageRating"] = "التقييم", ["Rating"] = "التقييم", ["Evaluation"] = "التقدير",
        ["CircleId"] = "الحلقة", ["PreferredCircleId"] = "الحلقة المفضلة", ["ParentCircleId"] = "الحلقة الأساسية",
        ["TeacherId"] = "المحفظ", ["RecipientTeacherId"] = "المحفظ المستلم", ["RecipientType"] = "المستلم",
        ["StudentId"] = "الطالب", ["StudentIds"] = "الطلاب",
        ["Password"] = "كلمة المرور", ["CurrentPassword"] = "كلمة المرور الحالية", ["NewPassword"] = "كلمة المرور الجديدة",
        ["Code"] = "رمز التحقق", ["Date"] = "التاريخ", ["SessionDate"] = "تاريخ الجلسة", ["LeaveDate"] = "تاريخ الإذن",
        ["DueDate"] = "تاريخ الاستحقاق", ["StartDate"] = "تاريخ البداية", ["EndDate"] = "تاريخ النهاية",
        ["Month"] = "الشهر", ["Year"] = "السنة", ["Time"] = "الوقت", ["PreferredTime"] = "الوقت المفضل",
        ["Amount"] = "المبلغ", ["Description"] = "الوصف", ["Category"] = "التصنيف", ["Content"] = "المحتوى",
        ["Status"] = "الحالة", ["Type"] = "النوع", ["Kind"] = "النوع", ["Notes"] = "الملاحظات", ["Note"] = "الملاحظة",
        ["SurahName"] = "السورة", ["ToSurahName"] = "سورة النهاية", ["Verses"] = "الآيات",
        ["MatnName"] = "اسم المتن", ["Portion"] = "المقدار", ["CenterName"] = "اسم المركز", ["File"] = "الملف",
        ["Permissions"] = "الصلاحيات", ["Role"] = "الدور"
    };

    /// <summary>بديل الاستجابة الافتراضية: message عربية جاهزة للعرض، وerrors للتفاصيل كما كانت.</summary>
    public static IActionResult CreateResponse(ActionContext context)
    {
        var details = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "بيانات غير صحيحة"
        };
        details.Extensions["message"] = BuildMessage(context.ModelState);
        return new BadRequestObjectResult(details);
    }

    public static string BuildMessage(ModelStateDictionary modelState)
    {
        var parts = new List<string>();
        foreach (var (key, entry) in modelState)
        {
            var fromJson = key.StartsWith('$');
            // "$.records[0].studentId" ← studentId
            var field = Regex.Replace(key.TrimStart('$'), @"\[\d+\]", "").Split('.').Last();
            foreach (var error in entry.Errors)
            {
                if (!FieldLabels.TryGetValue(field, out var label))
                {
                    // معامل الطلب نفسه (request/dto) يُذكر مع كل خطأ JSON ولا يفيد المستخدم
                    if (field.Length == 0 || field is "request" or "dto") continue;
                    label = field;
                }
                parts.Add(Describe(label, error.ErrorMessage, fromJson));
            }
        }

        return parts.Count > 0
            ? string.Join(" — ", parts.Distinct())
            : "البيانات المرسلة ناقصة أو صيغتها غير صحيحة";
    }

    private static string Describe(string label, string error, bool fromJson)
    {
        if (Regex.IsMatch(error, @"\p{IsArabic}")) return error;
        if (!fromJson && error.Contains("required", StringComparison.OrdinalIgnoreCase))
            return $"حقل «{label}» مطلوب";
        var min = Regex.Match(error, @"minimum length of '?(\d+)");
        if (min.Success)
            return $"حقل «{label}» يجب ألا يقل عن {min.Groups[1].Value} أحرف";
        return $"قيمة حقل «{label}» غير صحيحة";
    }
}

/// <summary>رسائل ASP.NET Identity (كلمة المرور، تكرار الحساب) بالعربية.</summary>
public class ArabicIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    public override IdentityError DefaultError() => Error(nameof(DefaultError), "حدث خطأ غير متوقع في الحساب");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "عُدّلت بيانات الحساب من مكان آخر. حدّث الصفحة وأعد المحاولة");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "كلمة المرور الحالية غير صحيحة");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "رمز التحقق غير صالح أو انتهت صلاحيته");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), $"اسم المستخدم «{userName}» غير صالح");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"اسم المستخدم أو رقم الهاتف «{userName}» مستخدم مسبقاً");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "البريد الإلكتروني غير صالح");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "البريد الإلكتروني مستخدم مسبقاً");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"كلمة المرور يجب ألا تقل عن {length} أحرف");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "كلمة المرور يجب أن تحتوي على رقم واحد على الأقل");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "كلمة المرور يجب أن تحتوي على حرف إنجليزي صغير");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "كلمة المرور يجب أن تحتوي على حرف إنجليزي كبير");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "كلمة المرور يجب أن تحتوي على رمز مثل ! أو #");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"كلمة المرور يجب أن تحتوي على {uniqueChars} أحرف مختلفة على الأقل");
}
