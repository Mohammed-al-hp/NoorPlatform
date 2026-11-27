namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس سجلات التسميع. الأنواع الثلاثة — حفظ ومراجعة القرآن (<see cref="HifzRecord"/>)،
/// المتن (<see cref="MatnRecord"/>)، والاختبار الشفوي (<see cref="OralExamSession"/>) —
/// محفوظة في جدول واحد هو HifzRecords، ويميّز بينها العمود RecordKind
/// (وراثة «جدول واحد للتسلسل» TPH). الأعمدة المتشابهة (التاريخ، التقدير، الملاحظات، النقاط) مشتركة.
/// </summary>
public abstract class RecitationRecord
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
}
