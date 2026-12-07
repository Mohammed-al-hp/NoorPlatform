namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس جدول الحلقات (Circles): نوعان من الصفوف يميّز بينهما العمود RowType (وراثة TPH):
/// الحلقة نفسها (<see cref="Circle"/>)، وتسجيل طالب في حلقة إضافية (<see cref="CircleEnrollment"/>)
/// الذي يشير إلى صف الحلقة في الجدول نفسه.
/// </summary>
public abstract class CircleRecord
{
    public int Id { get; set; }
}
