using System.ComponentModel.DataAnnotations;

namespace NoorPlatform.Core.Entities;

/// <summary>
/// إعداد واحد من إعدادات المركز (مفتاح ← قيمة). يحل محل جدول الإعدادات العريض:
/// إضافة إعداد جديد لا تحتاج تعديل الجدول. القيم نصية بصيغة ثابتة لا تتأثر بلغة الخادم.
/// قائمة المتون محفوظة أيضاً هنا تحت المفتاح <c>Matns</c> (JSON).
/// </summary>
public class Setting
{
    [Key]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
