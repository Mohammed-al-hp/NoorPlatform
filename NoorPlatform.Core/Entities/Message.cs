namespace NoorPlatform.Core.Entities;

public enum MessageRecipientType
{
    Teacher,    // موجهة لمحفّظ محدد
    Admin,      // موجهة للإدارة
    Parent      // موجهة للأسرة: ولي الأمر أو الطالب (RecipientUserId)
}

public enum MessageKind
{
    General,
    LeaveRequest
}

public enum LeaveRequestStatus
{
    Pending,
    Approved,
    Rejected
}

public class Message
{
    public int Id { get; set; }

    public int SenderUserId { get; set; }
    public User SenderUser { get; set; } = null!;

    public MessageRecipientType RecipientType { get; set; }

    // فقط لو RecipientType == Teacher
    public int? RecipientTeacherId { get; set; }
    public User? RecipientTeacher { get; set; } // حساب المحفّظ

    // فقط لو RecipientType == Parent (رسالة أو رد موجّه لولي الأمر أو الطالب)
    public int? RecipientUserId { get; set; }
    public User? RecipientUser { get; set; }

    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;

    // للردود (Thread بسيط)
    public int? ParentMessageId { get; set; }
    public Message? ParentMessage { get; set; }

    // طلب الإذن: رسالة أصلية يرسلها ولي الأمر أو الطالب عن طالب محدد ليوم محدد
    public MessageKind Kind { get; set; } = MessageKind.General;
    public int? StudentId { get; set; }
    public Student? Student { get; set; }
    public DateTime? LeaveDate { get; set; }
    public LeaveRequestStatus? LeaveStatus { get; set; }
    public DateTime? LeaveDecidedAt { get; set; }
}
