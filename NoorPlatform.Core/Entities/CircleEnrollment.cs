namespace NoorPlatform.Core.Entities;

/// <summary>
/// تسجيل طالب في حلقة إضافية (غير حلقته الرسمية). صف من نوع Enrollment في جدول الحلقات نفسه.
/// </summary>
public class CircleEnrollment : CircleRecord
{
    public int CircleId { get; set; }
    public Circle Circle { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}
