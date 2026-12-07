using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Controllers;

/// <summary>
/// المراسلة بين الأسرة (ولي الأمر أو الطالب) والمحفّظ أو الإدارة، في محادثات من مستوى واحد:
/// رسالة أصلية وردود عليها. طلب الإذن رسالة أصلية من نوع خاص لها تاريخ وحالة،
/// وموافقة المحفّظ عليها تسجّل غياب الطالب «بإذن» في ذلك اليوم.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private const int MaxContentLength = 2000;
    private const int LeaveMaxDaysAhead = 60;
    private const int LeaveMaxDaysBack = 7;

    private readonly NoorDbContext _context;
    private readonly InAppNotificationService _notifications;

    public MessagesController(NoorDbContext context, InAppNotificationService notifications)
    {
        _context = context;
        _notifications = notifications;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ═══════════════════════════ الأسرة: ولي الأمر والطالب ═══════════════════════════

    // GET /api/messages/compose-options — المحفّظون المتاحون للمراسلة، والطلاب الذين يمكن طلب إذن لهم
    [HttpGet("compose-options")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> GetComposeOptions()
    {
        var family = await GetFamilyAsync();
        if (family == null)
            return NotFound(new { message = "لم يُعثر على بيانات الحساب" });

        return Ok(new
        {
            teachers = await TeachersOfAsync(family),
            students = family.Students.Select(s => new { s.Id, s.FullName }),
            leaveMinDate = LibyaTime.Today.AddDays(-LeaveMaxDaysBack).ToString("yyyy-MM-dd"),
            leaveMaxDate = LibyaTime.Today.AddDays(LeaveMaxDaysAhead).ToString("yyyy-MM-dd")
        });
    }

    // GET /api/messages/available-recipients — قائمة المحفّظين فقط (للعملاء الأقدم)
    [HttpGet("available-recipients")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> GetAvailableRecipients()
    {
        var family = await GetFamilyAsync();
        return family == null ? Ok(Array.Empty<object>()) : Ok(await TeachersOfAsync(family));
    }

    // POST /api/messages — رسالة جديدة أو طلب إذن من ولي الأمر أو الطالب
    [HttpPost]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> Send([FromBody] SendMessageRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            return BadRequest(new { message = request.IsLeaveRequest ? "اكتب سبب طلب الإذن" : "نص الرسالة مطلوب" });
        if (content.Length > MaxContentLength)
            return BadRequest(new { message = $"الرسالة طويلة جداً (الحد {MaxContentLength} حرف)" });

        var family = await GetFamilyAsync();
        if (family == null)
            return NotFound(new { message = "لم يُعثر على بيانات الحساب" });

        // الأسرة تراسل المحفّظ أو الإدارة فقط (النوع Parent مخصص لما يصل إليها)
        if (!Enum.TryParse<MessageRecipientType>(request.RecipientType, true, out var recipientType)
            || recipientType is not (MessageRecipientType.Teacher or MessageRecipientType.Admin))
            return BadRequest(new { message = "نوع المستلم غير صالح" });

        User? recipientTeacher = null;
        if (recipientType == MessageRecipientType.Teacher)
        {
            if (!request.RecipientTeacherId.HasValue)
                return BadRequest(new { message = "يجب تحديد المحفّظ المستلم" });
            if (!family.TeacherIds.Contains(request.RecipientTeacherId.Value))
                return StatusCode(403, new { message = "يمكنك مراسلة محفّظ حلقتك فقط" });
            recipientTeacher = await _context.Teachers.FirstOrDefaultAsync(t => t.Id == request.RecipientTeacherId.Value);
            if (recipientTeacher == null)
                return BadRequest(new { message = "المحفّظ غير موجود" });
        }

        var message = new Message
        {
            SenderUserId = family.UserId,
            RecipientType = recipientType,
            RecipientTeacherId = recipientTeacher?.Id,
            Content = content
        };

        if (request.IsLeaveRequest)
        {
            var error = await ApplyLeaveRequestAsync(message, request, family);
            if (error != null) return error;
        }
        else if (request.ParentMessageId.HasValue)
        {
            // متابعة محادثة قائمة: الرد يُربط دائماً بالرسالة الأصلية حتى يظهر في المحادثة
            var root = await FindRootAsync(request.ParentMessageId.Value);
            if (root == null || (root.SenderUserId != family.UserId && root.RecipientUserId != family.UserId))
                return BadRequest(new { message = "الرسالة الأصلية غير موجودة" });
            message.ParentMessageId = root.Id;
        }

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var senderName = await UserNameAsync(family.UserId) ?? "ولي أمر";
        var title = message.Kind == MessageKind.LeaveRequest
            ? $"طلب إذن من {senderName}"
            : $"رسالة جديدة من {senderName}";
        await _notifications.NotifyUsersAsync(await StaffRecipientsAsync(recipientTeacher?.Id),
            NotificationKinds.Message, title, LeaveSummary(message, family) ?? message.Content, "messages");

        return Ok(new
        {
            message = message.Kind == MessageKind.LeaveRequest
                ? "تم إرسال طلب الإذن. سيصلك الرد عند موافقة المحفّظ."
                : "تم إرسال الرسالة بنجاح",
            messageId = message.Id
        });
    }

    // GET /api/messages/sent — رسائل الأسرة المُرسَلة مع ردودها (للعملاء الأقدم)
    [HttpGet("sent")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> GetSentMessages()
    {
        var userId = CurrentUserId;
        var messages = await _context.Messages
            .Where(m => m.SenderUserId == userId && m.ParentMessageId == null)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new
            {
                m.Id,
                m.Content,
                m.CreatedAt,
                m.IsRead,
                RecipientType = m.RecipientType.ToString(),
                RecipientName = m.RecipientType == MessageRecipientType.Admin
                    ? "إدارة المركز"
                    : (m.RecipientTeacher != null ? m.RecipientTeacher.FullName : "—"),
                Kind = m.Kind.ToString(),
                LeaveDate = m.LeaveDate,
                LeaveStatus = m.LeaveStatus.HasValue ? m.LeaveStatus.Value.ToString() : null,
                Replies = _context.Messages
                    .Where(r => r.ParentMessageId == m.Id && r.RecipientUserId == userId)
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new { r.Id, r.Content, r.CreatedAt, SenderName = r.SenderUser.FullName })
                    .ToList()
            })
            .ToListAsync();

        return Ok(messages);
    }

    // GET /api/messages/threads — كل محادثات الأسرة: ما أرسلته وما بدأه المحفّظ/الإدارة معها، مع الردود
    [HttpGet("threads")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> GetFamilyThreads()
    {
        var userId = CurrentUserId;
        var threads = await _context.Messages
            .Where(m => m.ParentMessageId == null && (m.SenderUserId == userId || m.RecipientUserId == userId))
            .OrderByDescending(m => _context.Messages.Where(r => r.ParentMessageId == m.Id).Max(r => (DateTime?)r.CreatedAt) ?? m.CreatedAt)
            .Select(m => new
            {
                m.Id,
                m.Content,
                m.CreatedAt,
                Direction = m.SenderUserId == userId ? "out" : "in",
                CounterpartName = m.SenderUserId == userId
                    ? (m.RecipientType == MessageRecipientType.Admin
                        ? "إدارة المركز"
                        : (m.RecipientTeacher != null ? m.RecipientTeacher.FullName : "—"))
                    : m.SenderUser.FullName,
                HasUnread = (m.RecipientUserId == userId && !m.IsRead) ||
                    _context.Messages.Any(r => r.ParentMessageId == m.Id && r.RecipientUserId == userId && !r.IsRead),
                Kind = m.Kind.ToString(),
                LeaveDate = m.LeaveDate,
                LeaveStatus = m.LeaveStatus.HasValue ? m.LeaveStatus.Value.ToString() : null,
                StudentName = m.Student != null ? m.Student.User.FullName : null,
                Replies = _context.Messages
                    .Where(r => r.ParentMessageId == m.Id)
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new { r.Id, r.Content, r.CreatedAt, SenderName = r.SenderUser.FullName, IsMine = r.SenderUserId == userId })
                    .ToList()
            })
            .ToListAsync();

        return Ok(threads);
    }

    // POST /api/messages/threads/read — تعليم ما وصل للأسرة كمقروء (عند فتح صفحة الرسائل)
    [HttpPost("threads/read")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> MarkFamilyThreadsRead()
    {
        var userId = CurrentUserId;
        var unread = await _context.Messages.Where(m => m.RecipientUserId == userId && !m.IsRead).ToListAsync();
        foreach (var m in unread) m.IsRead = true;
        if (unread.Count > 0)
            await _context.SaveChangesAsync();
        return Ok(new { updated = unread.Count });
    }

    // POST /api/messages/{id}/parent-reply — رد الأسرة داخل محادثة (يُوجَّه تلقائياً للطرف الآخر)
    [HttpPost("{id}/parent-reply")]
    [Authorize(Roles = "Parent,Student")]
    public async Task<IActionResult> FamilyReply(int id, [FromBody] ReplyMessageRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            return BadRequest(new { message = "نص الرد مطلوب" });
        if (content.Length > MaxContentLength)
            return BadRequest(new { message = $"الرد طويل جداً (الحد {MaxContentLength} حرف)" });

        var userId = CurrentUserId;
        var root = await FindRootAsync(id);
        if (root == null || (root.SenderUserId != userId && root.RecipientUserId != userId))
            return NotFound(new { message = "الرسالة غير موجودة" });

        // الطرف الآخر: مستلم رسالة الأسرة الأصلية، أو مُرسِل الرسالة التي بدأها المحفّظ/الإدارة
        MessageRecipientType recipientType;
        int? recipientTeacherId;
        if (root.SenderUserId == userId)
        {
            recipientType = root.RecipientType;
            recipientTeacherId = root.RecipientTeacherId;
        }
        else
        {
            var teacher = await _context.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == root.SenderUserId);
            recipientType = teacher != null ? MessageRecipientType.Teacher : MessageRecipientType.Admin;
            recipientTeacherId = teacher?.Id;
        }

        var reply = new Message
        {
            SenderUserId = userId,
            RecipientType = recipientType,
            RecipientTeacherId = recipientTeacherId,
            ParentMessageId = root.Id,
            Content = content
        };
        _context.Messages.Add(reply);
        await _context.SaveChangesAsync();

        var senderName = await UserNameAsync(userId) ?? "ولي أمر";
        await _notifications.NotifyUsersAsync(await StaffRecipientsAsync(recipientTeacherId),
            NotificationKinds.Message, $"رد جديد من {senderName}", reply.Content, "messages");
        return Ok(new { message = "تم إرسال الرد" });
    }

    // ═══════════════════════════ المحفّظ والإدارة ═══════════════════════════

    // GET /api/messages/inbox — محادثات المحفّظ/الإدارة: الواردة من الأسر + التي بدأها هو مع ولي أمر
    [HttpGet("inbox")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetInbox()
    {
        var userId = CurrentUserId;
        var isAdmin = User.IsInRole("Admin");
        int? teacherId = null;
        if (!isAdmin)
        {
            var teacher = await _context.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == userId);
            if (teacher == null)
                return NotFound(new { message = "لم يُعثر على بيانات المحفّظ" });
            teacherId = teacher.Id;
        }

        // صندوق الإدارة مشترك بين المشرفين: ما بدأه أي مشرف يظهر للجميع.
        // محادثات الفريق: المحفّظ ↔ الإدارة (المحفّظ يرسل للإدارة Admin، والإدارة ترسل لمحفّظ Teacher).
        var roots = isAdmin
            ? _context.Messages.Where(m => m.ParentMessageId == null &&
                (m.RecipientType == MessageRecipientType.Admin ||
                 ((m.RecipientType == MessageRecipientType.Parent || m.RecipientType == MessageRecipientType.Teacher) &&
                  m.SenderUser.Role == UserRole.Admin)))
            : _context.Messages.Where(m => m.ParentMessageId == null &&
                ((m.RecipientType == MessageRecipientType.Teacher && m.RecipientTeacherId == teacherId) ||
                 ((m.RecipientType == MessageRecipientType.Parent || m.RecipientType == MessageRecipientType.Admin) &&
                  m.SenderUserId == userId)));

        // الرسالة الأصلية «صادرة» إذا كان المستلم الطرف الآخر (ولي الأمر، أو المحفّظ للإدارة، أو الإدارة للمحفّظ)
        var outType = isAdmin ? MessageRecipientType.Teacher : MessageRecipientType.Admin;

        var messages = await roots
            .OrderByDescending(m => _context.Messages.Where(r => r.ParentMessageId == m.Id).Max(r => (DateTime?)r.CreatedAt) ?? m.CreatedAt)
            .Select(m => new
            {
                m.Id,
                m.Content,
                m.CreatedAt,
                // مقروءة = لا توجد في المحادثة رسالة موجهة لي لم تُقرأ
                IsRead = !((!m.IsRead &&
                        (isAdmin ? m.RecipientType == MessageRecipientType.Admin
                                 : m.RecipientType == MessageRecipientType.Teacher && m.RecipientTeacherId == teacherId)) ||
                    _context.Messages.Any(r => r.ParentMessageId == m.Id && !r.IsRead &&
                        (isAdmin ? r.RecipientType == MessageRecipientType.Admin
                                 : r.RecipientType == MessageRecipientType.Teacher && r.RecipientTeacherId == teacherId))),
                SenderName = m.SenderUser.FullName,
                SenderRole = m.SenderUser.Role.ToString(),
                Direction = m.RecipientType == MessageRecipientType.Parent || m.RecipientType == outType ? "out" : "in",
                CounterpartName = m.RecipientType == MessageRecipientType.Parent
                    ? (m.RecipientUser != null ? m.RecipientUser.FullName : "ولي الأمر")
                    : m.RecipientType == outType
                        ? (isAdmin ? (m.RecipientTeacher != null ? m.RecipientTeacher.FullName : "المحفّظ") : "إدارة المركز")
                        : m.SenderUser.FullName,
                CounterpartRole = m.RecipientType == MessageRecipientType.Parent
                    ? (m.RecipientUser != null ? m.RecipientUser.Role.ToString() : "Parent")
                    : m.RecipientType == outType
                        ? (isAdmin ? "Teacher" : "Admin")
                        : m.SenderUser.Role.ToString(),
                Kind = m.Kind.ToString(),
                m.StudentId,
                StudentName = m.Student != null ? m.Student.User.FullName : null,
                LeaveDate = m.LeaveDate,
                LeaveStatus = m.LeaveStatus.HasValue ? m.LeaveStatus.Value.ToString() : null,
                Replies = _context.Messages
                    .Where(r => r.ParentMessageId == m.Id)
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new
                    {
                        r.Id,
                        r.Content,
                        r.CreatedAt,
                        SenderName = r.SenderUser.FullName,
                        // «من الطرف الآخر» (الاسم قديم: كان الطرف الآخر دائماً الأسرة)؛ في محادثات الفريق هو المحفّظ أو الإدارة
                        FromParent = isAdmin ? r.SenderUser.Role != UserRole.Admin : r.SenderUserId != userId
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(messages);
    }

    // GET /api/messages/pending-leaves/count — عدد طلبات الإذن المنتظرة (شارة القائمة)
    [HttpGet("pending-leaves/count")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> CountPendingLeaves()
    {
        var addressedToMe = await StaffAddressFilterAsync();
        var count = await _context.Messages
            .Where(m => m.ParentMessageId == null && m.Kind == MessageKind.LeaveRequest && m.LeaveStatus == LeaveRequestStatus.Pending)
            .Where(addressedToMe)
            .CountAsync();
        return Ok(new { count });
    }

    // POST /api/messages/{id}/leave-decision — قبول أو رفض طلب إذن
    [HttpPost("{id}/leave-decision")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> DecideLeave(int id, [FromBody] LeaveDecisionRequest request)
    {
        var root = await FindRootAsync(id);
        if (root == null || root.Kind != MessageKind.LeaveRequest || root.StudentId == null || root.LeaveDate == null)
            return NotFound(new { message = "طلب الإذن غير موجود" });
        if (!await IsStaffParticipantAsync(root))
            return Forbid();
        if (root.LeaveStatus != LeaveRequestStatus.Pending)
            return Conflict(new { message = "تم الرد على هذا الطلب مسبقاً" });

        var note = request.Note?.Trim();
        if (note is { Length: > 500 })
            return BadRequest(new { message = "الملاحظة طويلة جداً (الحد 500 حرف)" });

        var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == root.StudentId);
        if (student == null)
            return NotFound(new { message = "الطالب غير موجود" });
        if (!await AuthorizationHelpers.CanAccessStudentAsync(_context, User, student.Id))
            return Forbid();

        var date = root.LeaveDate.Value.Date;
        var attendanceNote = string.Empty;
        root.LeaveStatus = request.Approve ? LeaveRequestStatus.Approved : LeaveRequestStatus.Rejected;
        root.LeaveDecidedAt = DateTime.UtcNow;
        root.IsRead = true;

        if (request.Approve)
            attendanceNote = await RecordExcusedAbsenceAsync(student, date, root.Content);

        var dateText = ArabicDate.Format(date);
        var replyText = request.Approve
            ? $"✅ تمت الموافقة على إذن {student.User.FullName} ليوم {dateText}.{attendanceNote}"
            : $"❌ لم تتم الموافقة على إذن {student.User.FullName} ليوم {dateText}.";
        if (!string.IsNullOrEmpty(note))
            replyText += $"\n{note}";

        _context.Messages.Add(new Message
        {
            SenderUserId = CurrentUserId,
            RecipientType = MessageRecipientType.Parent,
            RecipientUserId = root.SenderUserId,
            ParentMessageId = root.Id,
            Content = replyText
        });
        await _context.SaveChangesAsync();

        await _notifications.NotifyUsersAsync(new[] { root.SenderUserId }, NotificationKinds.MessageReply,
            request.Approve ? "تمت الموافقة على طلب الإذن" : "تم رفض طلب الإذن", replyText, "messages", student.Id);

        return Ok(new
        {
            message = request.Approve ? "تمت الموافقة وسُجّل الغياب بإذن" : "تم رفض الطلب وإبلاغ المرسل",
            status = root.LeaveStatus.ToString()
        });
    }

    // PATCH /api/messages/{id}/read — تعليم المحادثة كمقروءة
    [HttpPatch("{id}/read")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var root = await FindRootAsync(id);
        if (root == null)
            return NotFound();
        if (!await IsStaffParticipantAsync(root))
            return Forbid();

        await MarkConversationReadAsync(root.Id);
        await _context.SaveChangesAsync();
        return Ok(new { message = "تم التعليم كمقروءة" });
    }

    // POST /api/messages/{id}/reply — رد المحفّظ/الإدارة داخل محادثة مع الأسرة
    [HttpPost("{id}/reply")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> Reply(int id, [FromBody] ReplyMessageRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            return BadRequest(new { message = "نص الرد مطلوب" });
        if (content.Length > MaxContentLength)
            return BadRequest(new { message = $"الرد طويل جداً (الحد {MaxContentLength} حرف)" });

        var root = await FindRootAsync(id);
        if (root == null)
            return NotFound(new { message = "الرسالة غير موجودة" });
        if (!await IsStaffParticipantAsync(root))
            return Forbid();

        if (await IsStaffThreadAsync(root))
            return await ReplyInStaffThreadAsync(root, content);

        var familyUserId = root.RecipientType == MessageRecipientType.Parent ? root.RecipientUserId : root.SenderUserId;
        if (familyUserId == null)
            return BadRequest(new { message = "تعذر تحديد الطرف الآخر في هذه المحادثة" });

        _context.Messages.Add(new Message
        {
            SenderUserId = CurrentUserId,
            RecipientType = MessageRecipientType.Parent,
            RecipientUserId = familyUserId,
            ParentMessageId = root.Id,
            Content = content
        });

        // الرد يعني قراءة ما وصل في المحادثة
        await MarkConversationReadAsync(root.Id);
        await _context.SaveChangesAsync();
        await _notifications.NotifyUsersAsync(new[] { familyUserId.Value }, NotificationKinds.MessageReply,
            "رد جديد على رسالتك", content, "messages");
        return Ok(new { message = "تم إرسال الرد" });
    }

    // POST /api/messages/to-parent — المحفّظ/الإدارة يبدأ رسالة جديدة لولي أمر
    [HttpPost("to-parent")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> SendToParent([FromBody] SendToParentRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            return BadRequest(new { message = "نص الرسالة مطلوب" });
        if (content.Length > MaxContentLength)
            return BadRequest(new { message = $"الرسالة طويلة جداً (الحد {MaxContentLength} حرف)" });

        var allowed = await ParentRecipientsQuery().AnyAsync(p => p.Id == request.ParentUserId);
        if (!allowed)
            return BadRequest(new { message = "ولي الأمر غير موجود أو ليس من أولياء أمور طلابك" });

        var userId = CurrentUserId;
        var message = new Message
        {
            SenderUserId = userId,
            RecipientType = MessageRecipientType.Parent,
            RecipientUserId = request.ParentUserId,
            Content = content
        };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var senderName = await UserNameAsync(userId) ?? "المركز";
        await _notifications.NotifyUsersAsync(new[] { request.ParentUserId }, NotificationKinds.Message,
            $"رسالة جديدة من {senderName}", message.Content, "messages");
        return Ok(new { message = "تم إرسال الرسالة إلى ولي الأمر", messageId = message.Id });
    }

    // ═══════════════════════════ محادثات الفريق: المحفّظ ↔ الإدارة ═══════════════════════════

    // POST /api/messages/to-admin — المحفّظ يبدأ رسالة للإدارة (تصل لكل المشرفين في صندوقهم المشترك)
    [HttpPost("to-admin")]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> SendToAdmin([FromBody] SendStaffMessageRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (ValidateContent(content) is { } invalid)
            return invalid;

        var userId = CurrentUserId;
        if (!await _context.Teachers.AnyAsync(t => t.Id == userId))
            return NotFound(new { message = "لم يُعثر على بيانات المحفّظ" });

        var message = new Message
        {
            SenderUserId = userId,
            RecipientType = MessageRecipientType.Admin,
            Content = content
        };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var senderName = await UserNameAsync(userId) ?? "المحفّظ";
        await _notifications.NotifyUsersAsync(await StaffRecipientsAsync(null), NotificationKinds.Message,
            $"رسالة جديدة من المحفّظ {senderName}", content, "messages");
        return Ok(new { message = "تم إرسال الرسالة إلى الإدارة", messageId = message.Id });
    }

    // POST /api/messages/to-teacher — الإدارة تبدأ رسالة لمحفّظ
    [HttpPost("to-teacher")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SendToTeacher([FromBody] SendStaffMessageRequest request)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (ValidateContent(content) is { } invalid)
            return invalid;

        var teacher = request.TeacherUserId is int tid
            ? await _context.Teachers.FirstOrDefaultAsync(t => t.Id == tid && t.IsActive)
            : null;
        if (teacher == null)
            return BadRequest(new { message = "المحفّظ غير موجود أو غير نشط" });

        var message = new Message
        {
            SenderUserId = CurrentUserId,
            RecipientType = MessageRecipientType.Teacher,
            RecipientTeacherId = teacher.Id,
            Content = content
        };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        await _notifications.NotifyUsersAsync(new[] { teacher.Id }, NotificationKinds.Message,
            "رسالة جديدة من الإدارة", content, "messages");
        return Ok(new { message = "تم إرسال الرسالة إلى المحفّظ", messageId = message.Id });
    }

    // GET /api/messages/teacher-recipients — المحفّظون النشطون (لرسالة من الإدارة)
    [HttpGet("teacher-recipients")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetTeacherRecipients()
    {
        var teachers = await _context.Teachers.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.FullName)
            .Select(t => new { userId = t.Id, fullName = t.FullName })
            .ToListAsync();
        return Ok(teachers);
    }

    // GET /api/messages/parent-recipients — أولياء الأمور الذين يمكن مراسلتهم (كلهم للإدارة، أولياء طلابه للمحفّظ)
    [HttpGet("parent-recipients")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetParentRecipients()
    {
        var parents = await ParentRecipientsQuery()
            .OrderBy(p => p.FullName)
            .Select(p => new
            {
                userId = p.Id,
                fullName = p.FullName,
                children = p.Children.Select(c => c.User.FullName).ToList()
            })
            .ToListAsync();
        return Ok(parents);
    }

    // ═══════════════════════════ مساعدات ═══════════════════════════

    private sealed record FamilyStudent(int Id, string FullName, int? CircleTeacherId, List<int> ExtraTeacherIds);

    /// <summary>الأسرة المرسِلة: ولي الأمر مع أبنائه، أو الطالب نفسه، ومحفّظو حلقاتهم.</summary>
    private sealed record FamilyContext(int UserId, List<FamilyStudent> Students)
    {
        public HashSet<int> TeacherIds { get; } = Students
            .SelectMany(s => s.ExtraTeacherIds.Append(s.CircleTeacherId ?? 0))
            .Where(id => id > 0)
            .ToHashSet();
    }

    private async Task<FamilyContext?> GetFamilyAsync()
    {
        var userId = CurrentUserId;
        IQueryable<Student> students;
        if (User.IsInRole("Parent"))
        {
            if (!await _context.Parents.AnyAsync(p => p.Id == userId))
                return null;
            students = _context.Students.Where(s => s.Parent != null && s.Parent.Id == userId);
        }
        else
        {
            students = _context.Students.Where(s => s.UserId == userId);
        }

        var raw = await students.AsNoTracking()
            .OrderBy(s => s.User.FullName)
            .Select(s => new
            {
                s.Id,
                s.User.FullName,
                CircleTeacherId = s.Circle != null ? s.Circle.TeacherId : null,
                ExtraTeacherIds = s.ExtraEnrollments.Where(e => e.Circle.TeacherId != null).Select(e => e.Circle.TeacherId!.Value).ToList()
            })
            .ToListAsync();
        var rows = raw.Select(s => new FamilyStudent(s.Id, s.FullName, s.CircleTeacherId, s.ExtraTeacherIds)).ToList();

        if (rows.Count == 0 && User.IsInRole("Student"))
            return null;
        return new FamilyContext(userId, rows);
    }

    private async Task<List<TeacherOption>> TeachersOfAsync(FamilyContext family)
    {
        var ids = family.TeacherIds.ToList();
        return await _context.Teachers.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .OrderBy(t => t.FullName)
            .Select(t => new TeacherOption(t.Id, t.FullName))
            .ToListAsync();
    }

    private sealed record TeacherOption(int Id, string FullName);

    /// <summary>يتحقق من طلب الإذن ويملأ حقوله. يعيد نتيجة خطأ أو null عند النجاح.</summary>
    private async Task<IActionResult?> ApplyLeaveRequestAsync(Message message, SendMessageRequest request, FamilyContext family)
    {
        var studentId = request.StudentId ?? (family.Students.Count == 1 ? family.Students[0].Id : (int?)null);
        if (studentId == null)
            return BadRequest(new { message = "اختر الابن الذي تطلب له الإذن" });
        if (family.Students.All(s => s.Id != studentId))
            return StatusCode(403, new { message = "لا يمكنك طلب إذن لهذا الطالب" });

        if (request.LeaveDate == null)
            return BadRequest(new { message = "حدد يوم الإذن" });
        var date = request.LeaveDate.Value.Date;
        var today = LibyaTime.Today;
        if (date < today.AddDays(-LeaveMaxDaysBack) || date > today.AddDays(LeaveMaxDaysAhead))
            return BadRequest(new { message = $"يوم الإذن يجب أن يكون خلال {LeaveMaxDaysBack} أيام مضت أو {LeaveMaxDaysAhead} يوماً قادمة" });

        var duplicate = await _context.Messages.AnyAsync(m =>
            m.Kind == MessageKind.LeaveRequest && m.StudentId == studentId && m.LeaveDate == date &&
            m.LeaveStatus != LeaveRequestStatus.Rejected);
        if (duplicate)
            return Conflict(new { message = "يوجد طلب إذن لهذا اليوم مسبقاً" });

        message.Kind = MessageKind.LeaveRequest;
        message.StudentId = studentId;
        message.LeaveDate = date;
        message.LeaveStatus = LeaveRequestStatus.Pending;
        return null;
    }

    private static string? LeaveSummary(Message message, FamilyContext family)
    {
        if (message.Kind != MessageKind.LeaveRequest || message.LeaveDate == null) return null;
        var name = family.Students.FirstOrDefault(s => s.Id == message.StudentId)?.FullName ?? "الطالب";
        return $"إذن لـ{name} يوم {ArabicDate.Format(message.LeaveDate.Value)}: {message.Content}";
    }

    /// <summary>
    /// يسجّل «غائب بإذن» في الحضور الرئيسي لذلك اليوم. لا يغيّر سجلاً يثبت أن الطالب حضر فعلاً.
    /// يعيد جملة توضيحية تُلحق برد الموافقة عند الحاجة.
    /// </summary>
    private async Task<string> RecordExcusedAbsenceAsync(Student student, DateTime date, string reason)
    {
        var next = date.AddDays(1);
        var record = await _context.Attendances
            .Where(a => a.StudentId == student.Id && a.Date >= date && a.Date < next &&
                        (a.CircleId == null || !a.Circle!.IsExtra))
            .FirstOrDefaultAsync();

        if (record is { Status: AttendanceStatus.Present or AttendanceStatus.Late })
            return " (سُجّل حضوره في ذلك اليوم، فبقي سجل الحضور كما هو)";

        var settings = await _context.LoadSettingsAsync();
        var points = PointsLedger.ForAttendance(AttendanceStatus.ExcusedAbsence, settings);
        var note = reason.Length > 200 ? "إذن: " + reason[..197] + "…" : "إذن: " + reason;

        if (record == null)
        {
            _context.Attendances.Add(new Attendance
            {
                StudentId = student.Id,
                Date = date,
                CircleId = student.CircleId,
                Status = AttendanceStatus.ExcusedAbsence,
                Note = note,
                PointsAwarded = PointsLedger.Apply(student, 0, points)
            });
        }
        else
        {
            record.Status = AttendanceStatus.ExcusedAbsence;
            record.Note = note;
            record.PointsAwarded = PointsLedger.Apply(student, record.PointsAwarded, points);
        }
        return string.Empty;
    }

    /// <summary>أول رسالة في المحادثة (الردود تُربط دائماً بالرسالة الأصلية).</summary>
    private async Task<Message?> FindRootAsync(int id)
    {
        var msg = await _context.Messages.FindAsync(id);
        if (msg?.ParentMessageId is int rootId)
            msg = await _context.Messages.FindAsync(rootId);
        return msg;
    }

    /// <summary>المحفّظ/المشرف طرف في المحادثة: موجهة إليه، أو بدأها هو (أو أي مشرف لصندوق الإدارة).</summary>
    private async Task<bool> IsStaffParticipantAsync(Message root)
    {
        var userId = CurrentUserId;
        if (User.IsInRole("Admin"))
        {
            if (root.RecipientType == MessageRecipientType.Admin) return true;
            return root.RecipientType is MessageRecipientType.Parent or MessageRecipientType.Teacher &&
                   await _context.Users.AnyAsync(u => u.Id == root.SenderUserId && u.Role == UserRole.Admin);
        }
        var teacher = await _context.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == userId);
        if (teacher == null) return false;
        return (root.RecipientType == MessageRecipientType.Teacher && root.RecipientTeacherId == teacher.Id) ||
               (root.RecipientType is MessageRecipientType.Parent or MessageRecipientType.Admin && root.SenderUserId == userId);
    }

    /// <summary>محادثة فريق (محفّظ ↔ إدارة): بدأها محفّظ أو مشرف وليست موجهة لأسرة.</summary>
    private async Task<bool> IsStaffThreadAsync(Message root) =>
        root.RecipientType != MessageRecipientType.Parent &&
        await _context.Users.AnyAsync(u => u.Id == root.SenderUserId && (u.Role == UserRole.Admin || u.Role == UserRole.Teacher));

    /// <summary>رد داخل محادثة الفريق: من المحفّظ يذهب للإدارة، ومن الإدارة يذهب لمحفّظ المحادثة.</summary>
    private async Task<IActionResult> ReplyInStaffThreadAsync(Message root, string content)
    {
        var reply = new Message { SenderUserId = CurrentUserId, ParentMessageId = root.Id, Content = content };
        List<int> notify;
        string title;
        if (User.IsInRole("Admin"))
        {
            var teacherId = root.RecipientType == MessageRecipientType.Teacher ? root.RecipientTeacherId : root.SenderUserId;
            if (teacherId == null)
                return BadRequest(new { message = "تعذر تحديد الطرف الآخر في هذه المحادثة" });
            reply.RecipientType = MessageRecipientType.Teacher;
            reply.RecipientTeacherId = teacherId;
            notify = new List<int> { teacherId.Value };
            title = "رد جديد من الإدارة";
        }
        else
        {
            reply.RecipientType = MessageRecipientType.Admin;
            notify = await StaffRecipientsAsync(null);
            title = $"رد جديد من المحفّظ {await UserNameAsync(CurrentUserId)}";
        }

        _context.Messages.Add(reply);
        await MarkConversationReadAsync(root.Id);
        await _context.SaveChangesAsync();
        await _notifications.NotifyUsersAsync(notify, NotificationKinds.MessageReply, title, content, "messages");
        return Ok(new { message = "تم إرسال الرد" });
    }

    private IActionResult? ValidateContent(string content)
    {
        if (content.Length == 0)
            return BadRequest(new { message = "نص الرسالة مطلوب" });
        if (content.Length > MaxContentLength)
            return BadRequest(new { message = $"الرسالة طويلة جداً (الحد {MaxContentLength} حرف)" });
        return null;
    }

    /// <summary>شرط «الرسالة موجهة للمستخدم الحالي» (للإدارة أو لملف المحفّظ).</summary>
    private async Task<System.Linq.Expressions.Expression<Func<Message, bool>>> StaffAddressFilterAsync()
    {
        if (User.IsInRole("Admin"))
            return m => m.RecipientType == MessageRecipientType.Admin;
        var userId = CurrentUserId;
        var teacherId = await _context.Teachers.Where(t => t.Id == userId).Select(t => (int?)t.Id).FirstOrDefaultAsync();
        return m => m.RecipientType == MessageRecipientType.Teacher && m.RecipientTeacherId == teacherId;
    }

    private async Task MarkConversationReadAsync(int rootId)
    {
        var addressedToMe = await StaffAddressFilterAsync();
        var unread = await _context.Messages
            .Where(m => (m.Id == rootId || m.ParentMessageId == rootId) && !m.IsRead)
            .Where(addressedToMe)
            .ToListAsync();
        foreach (var m in unread) m.IsRead = true;
    }

    /// <summary>من يُبلَّغ برسالة الأسرة: المحفّظ المحدد أو جميع المشرفين النشطين.</summary>
    private async Task<List<int>> StaffRecipientsAsync(int? teacherId) => teacherId.HasValue
        ? await _context.Teachers.Where(t => t.Id == teacherId.Value).Select(t => t.Id).ToListAsync()
        : await _context.Users.AsNoTracking().Where(u => u.Role == UserRole.Admin && u.IsActive).Select(u => u.Id).ToListAsync();

    private Task<string?> UserNameAsync(int userId) =>
        _context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync();

    /// <summary>أولياء الأمور المسموح مراسلتهم: كلهم للإدارة، وأولياء طلاب حلقاته (الرسمية والإضافية) للمحفّظ.</summary>
    private IQueryable<User> ParentRecipientsQuery()
    {
        if (User.IsInRole("Admin"))
            return _context.Parents.Where(p => p.IsActive);
        var students = StudentQueryHelper.ScopeForUser(_context, User);
        return _context.Parents.Where(p => p.IsActive && students.Any(s => s.ParentId == p.Id));
    }
}

public class SendMessageRequest
{
    public string RecipientType { get; set; } = string.Empty; // "Teacher" | "Admin"
    public int? RecipientTeacherId { get; set; }
    public string? Content { get; set; }
    public int? ParentMessageId { get; set; }

    /// <summary>"General" (الافتراضي) أو "LeaveRequest".</summary>
    public string? Kind { get; set; }
    public int? StudentId { get; set; }
    public DateTime? LeaveDate { get; set; }

    public bool IsLeaveRequest => string.Equals(Kind, nameof(MessageKind.LeaveRequest), StringComparison.OrdinalIgnoreCase);
}

public class ReplyMessageRequest
{
    public string? Content { get; set; }
}

public class SendToParentRequest
{
    public int ParentUserId { get; set; }
    public string? Content { get; set; }
}

public class SendStaffMessageRequest
{
    /// <summary>للإدارة فقط: المحفّظ المستلم.</summary>
    public int? TeacherUserId { get; set; }
    public string? Content { get; set; }
}

public class LeaveDecisionRequest
{
    public bool Approve { get; set; }
    public string? Note { get; set; }
}
