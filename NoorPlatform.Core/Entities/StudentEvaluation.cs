namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس جدول التقييمات (StudentEvaluations): سبعة أنواع في جدول واحد يميّز بينها العمود EvaluationKind
/// (وراثة «جدول واحد للتسلسل» TPH):
/// فترات التقييم (<see cref="EvaluationPeriod"/>)، وستة أنواع خاصة بالطالب (<see cref="StudentEvaluation"/>).
/// الأعمدة المتشابهة مشتركة: التاريخ، الدرجة، التقدير، الملاحظات، الحلقة، من سجّل ومتى.
/// </summary>
public abstract class EvaluationRecord
{
    public int Id { get; set; }
}

/// <summary>
/// سجل تقييم أو متابعة لطالب واحد: اللباس (<see cref="DressRecord"/>)، الصلاة (<see cref="PrayerDailyLog"/>)،
/// متابعة البيت (<see cref="ParentHomeFeedback"/>)، الهدف الشهري (<see cref="StudentMonthlyTarget"/>)،
/// تقييم الفترة (<see cref="StudentPeriodEvaluation"/>)، ومكافأة نجم الشهر (<see cref="CircleStarAward"/>).
/// </summary>
public abstract class StudentEvaluation : EvaluationRecord
{
    public int StudentId { get; set; }
}
