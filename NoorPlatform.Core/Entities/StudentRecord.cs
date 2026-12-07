namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس جدول الطلاب (Students): نوعان من الصفوف يميّز بينهما العمود StudentType (وراثة TPH):
/// الطالب المسجّل في المركز (<see cref="Student"/>)، والمتقدّم في قائمة الانتظار (<see cref="WaitingListEntry"/>)
/// الذي لم يُقبل بعد ولا حساب دخول له.
/// المشترك بينهما: الاسم والهاتف وولي الأمر ورقمه والحلقة والمستوى وتاريخ التسجيل.
/// </summary>
public abstract class StudentRecord
{
    public int Id { get; set; }
    /// <summary>مؤرشف (حذف ناعم). فلتر عام يخفي المؤرشفين من كل الاستعلامات.</summary>
    public bool IsDeleted { get; set; } = false;
}
