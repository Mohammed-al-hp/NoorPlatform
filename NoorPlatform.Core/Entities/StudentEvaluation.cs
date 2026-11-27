namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس سجلات تقييم الطالب ومتابعته. ستة أنواع في جدول واحد هو StudentEvaluations،
/// ويميّز بينها العمود EvaluationKind (وراثة «جدول واحد للتسلسل» TPH):
/// اللباس (<see cref="DressRecord"/>)، الصلاة (<see cref="PrayerDailyLog"/>)،
/// متابعة البيت (<see cref="ParentHomeFeedback"/>)، الهدف الشهري (<see cref="StudentMonthlyTarget"/>)،
/// تقييم الفترة (<see cref="StudentPeriodEvaluation"/>)، ومكافأة نجم الشهر (<see cref="CircleStarAward"/>).
/// الأعمدة المتشابهة مشتركة: التاريخ، الدرجة، التقدير، الملاحظات، من سجّل ومتى.
/// </summary>
public abstract class StudentEvaluation
{
    public int Id { get; set; }
    public int StudentId { get; set; }
}
