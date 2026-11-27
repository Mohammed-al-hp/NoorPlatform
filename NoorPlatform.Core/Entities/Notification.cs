namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس ما يُبلَّغ به المستخدمون. ثلاثة أنواع في جدول واحد هو Notifications،
/// ويميّز بينها العمود NotificationType (وراثة «جدول واحد للتسلسل» TPH):
/// إشعار لمستخدم واحد (<see cref="UserNotification"/>)، إعلان عام لفئة (<see cref="Announcement"/>)،
/// والتقرير الشهري المُرسل لولي الأمر (<see cref="MonthlyParentReport"/>).
/// العنوان والنص والطالب المعني وتاريخ الإنشاء أعمدة مشتركة.
/// </summary>
public abstract class Notification
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
