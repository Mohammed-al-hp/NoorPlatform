using System.Text.Json;

namespace NoorPlatform.Core.Entities;

/// <summary>
/// نشاط يظهر في «آخر النشاطات» بلوحة التحكم. ليس جدولاً مستقلاً:
/// يُحفظ صفاً في <see cref="AuditLog"/> بالإجراء <see cref="AuditAction.Activity"/>،
/// ونوع النشاط في EntityName، والوصف والأيقونة واللون في NewValues.
/// </summary>
public class ActivityEntry
{
    public int UserId { get; set; }
    /// <summary>للتوافق مع مواضع الإضافة القديمة فقط؛ الاسم يُقرأ من جدول المستخدمين عند العرض.</summary>
    public string UserName { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty; // Attendance, Hifz, Certificate, Student...
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Icon { get; set; } = "📌";
    public string Color { get; set; } = "blue";

    public AuditLog ToAuditLog() => new()
    {
        UserId = UserId.ToString(),
        Action = AuditAction.Activity,
        EntityName = ActivityType.Length > 100 ? ActivityType[..100] : ActivityType,
        EntityId = string.Empty,
        NewValues = JsonSerializer.Serialize(new ActivityDetails(Description, Icon, Color)),
        Timestamp = CreatedAt
    };

    public static ActivityDetails ReadDetails(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new ActivityDetails(string.Empty, "📌", "blue");
        try { return JsonSerializer.Deserialize<ActivityDetails>(json) ?? new ActivityDetails(string.Empty, "📌", "blue"); }
        catch (JsonException) { return new ActivityDetails(string.Empty, "📌", "blue"); }
    }
}

public record ActivityDetails(string Description, string Icon, string Color);
