namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس جدول التواصل والسجلات (Messages): كل ما «وقع أو أُرسل» في المنصة صف واحد فيه،
/// ويميّز بينها العمود EntryType (وراثة «جدول واحد للتسلسل» TPH):
/// <list type="bullet">
/// <item><see cref="Message"/> — رسالة بين الأسرة والمحفّظ أو الإدارة، وطلب الإذن، والردود.</item>
/// <item><see cref="UserNotification"/> — إشعار لمستخدم واحد (جرس الإشعارات).</item>
/// <item><see cref="Announcement"/> — إعلان عام لفئة من المستخدمين.</item>
/// <item><see cref="MonthlyParentReport"/> — التقرير الشهري المرسل لولي الأمر.</item>
/// <item><see cref="AuditLog"/> — سجل التدقيق ونشاطات لوحة التحكم.</item>
/// </list>
/// الأعمدة المتشابهة مشتركة: المرسل/الفاعل، المستلم، الطالب المعني، النص، النوع، الحالة، مقروء، الوقت.
/// </summary>
public abstract class CommunicationRecord
{
    public int Id { get; set; }
}
