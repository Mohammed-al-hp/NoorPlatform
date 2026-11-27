using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Api.Security;
using NoorPlatform.Api.Services;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;
using System.Security.Claims;

namespace NoorPlatform.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly NoorDbContext _context;
    private readonly MonthlyHifzRatingService _monthlyRating;
    private readonly CircleStarService _stars;

    public DashboardController(NoorDbContext context, MonthlyHifzRatingService monthlyRating, CircleStarService stars)
    {
        _context = context;
        _monthlyRating = monthlyRating;
        _stars = stars;
    }

    // GET /api/dashboard/stats
    // ─── إصلاح عالي: استخدام Task.WhenAll لتنفيذ الاستعلامات بشكل متوازٍ ───
    // ملاحظة: EF Core DbContext غير آمن للعمليات المتزامنة (Not Thread-Safe). 
    // لتنفيذ استعلامات متوازية، يجب إنشاء Scopes منفصلة لتجنب InvalidOperationException
    [HttpGet("stats")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetStats([FromServices] IServiceScopeFactory scopeFactory)
    {
        var isTeacher = User.IsInRole("Teacher");
        var isAdmin = User.IsInRole("Admin");
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var today = LibyaTime.Today;
        var weekStart = today.AddDays(-6);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);

        // إنشاء مهام متوازية باستخدام Contexts منفصلة لكل مهمة
        var studentsTask = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            IQueryable<Student> q = db.Students.AsNoTracking();
            if (isTeacher && !isAdmin)
            {
                var circleIds = db.Circles
                    .Where(c => c.Teacher != null && c.Teacher.UserId == userId)
                    .Select(c => c.Id);
                q = q.Where(s => s.CircleId != null && circleIds.Contains(s.CircleId.Value));
            }
            var total = await q.CountAsync();
            var thisMonth = await q.CountAsync(s => s.CreatedAt >= startOfMonth || s.RegistrationDate >= startOfMonth);
            return (total, thisMonth);
        });

        var teachersTask = Task.Run(async () =>
        {
            if (isTeacher && !isAdmin) return (1, 0);
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var total = await db.Teachers.CountAsync();
            var thisMonth = await db.Teachers.CountAsync(t => t.User.CreatedAt >= startOfMonth);
            return (total, thisMonth);
        });

        var circlesTask = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var q = db.Circles.AsNoTracking();
            if (isTeacher && !isAdmin) q = q.Where(c => c.Teacher!.UserId == userId);
            return await q.CountAsync();
        });

        var attendancesTask = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var q = db.Attendances.AsNoTracking();
            if (isTeacher && !User.IsInRole("Admin")) q = q.Where(a => a.Student!.Circle!.Teacher!.UserId == userId);

            var presentToday = await q.Where(a => a.Date.Date == today).SumAsync(a =>
     a.Status == AttendanceStatus.Present ? 1.0 :
     a.Status == AttendanceStatus.Late ? AttendanceScore.LateWeight :
     a.Status == AttendanceStatus.ExcusedAbsence ? AttendanceScore.ExcusedWeight : 0.0);
            var totalToday = await q.CountAsync(a => a.Date.Date == today);
            
            var last30Start = today.AddDays(-29);
            var rawAttendances = await q.Where(a => a.Date >= last30Start).Select(a => new { a.Date, a.Status }).ToListAsync();
            
            var weeklyRaw = rawAttendances
                .GroupBy(a => a.Date.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    Present = g.Count(a => a.Status == AttendanceStatus.Present),
                    Late = g.Count(a => a.Status == AttendanceStatus.Late),
                    Total = g.Count()
                })
                .ToList();
            
            return (presentToday, totalToday, weeklyRaw);
        });

        var hifzTask = Task.Run(async () =>
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NoorDbContext>();
            var q = db.HifzRecords.AsNoTracking();
            if (isTeacher && !isAdmin) q = q.Where(h => h.Student!.Circle!.Teacher!.UserId == userId);

            // ─── تحسين: الاعتماد على VerseCount الفعلي من قاعدة البيانات وتبسيط الحساب في الاستعلام ───
            var recent = await q.OrderByDescending(r => r.Date).Take(5)
                .Select(r => new {
                    studentName = r.Student.User.FullName,
                    circleName = r.Student.Circle != null ? r.Student.Circle.Name : "—",
                    surahName = r.SurahName,
                    verses = r.Verses,
                    evaluation = r.Evaluation,
                    progress = 0
                }).ToListAsync();
            
            var weeklyVerses = await q.Where(r => r.Type == RecordType.Memorization && r.Date >= weekStart)
                .SumAsync(r => r.VerseCount); // Use pre-calculated VerseCount efficiently

            return (recent, weeklyVerses);
        });

       

        // انتظار جميع المهام بشكل متوازٍ
        await Task.WhenAll(studentsTask, teachersTask, circlesTask, attendancesTask, hifzTask);

        var (totalStudents, studentsThisMonth) = studentsTask.Result;
        var (totalTeachers, teachersNewThisMonth) = teachersTask.Result;
        var totalCircles = circlesTask.Result;
        var (presentToday, totalToday, weeklyRaw) = attendancesTask.Result;
        var (recentHifz, weeklyVerses) = hifzTask.Result;
       

        var attendancePercent = totalToday > 0 ? (int)Math.Round((double)presentToday / totalToday * 100) : 0;

        string[] dayNames = { "الأحد", "الإثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };
        var weeklyAttendance = Enumerable.Range(0, 7).Select(i =>
        {
            var d = weekStart.AddDays(i).Date;
            var rec = weeklyRaw.FirstOrDefault(r => r.Date.Date == d);
            var attended = rec == null ? 0 : rec.Present + rec.Late;
            return new
            {
                dayName = dayNames[(int)d.DayOfWeek],
                date = d.ToString("yyyy-MM-dd"),
                percentage = rec != null && rec.Total > 0
                    ? (int)Math.Round((double)attended / rec.Total * 100)
                    : 0,
                present = rec?.Present ?? 0,
                late = rec?.Late ?? 0,
                total = rec?.Total ?? 0
            };
        }).ToList();

        // ── توزيع المستويات (بشكل تسلسلي خفيف لأنها قد لا تكون ثقيلة) ──
        var levelsQ = _context.Students.AsNoTracking().AsQueryable();
        if (isTeacher && !isAdmin) levelsQ = levelsQ.Where(s => s.Circle!.Teacher!.UserId == userId);
        
        var levels = await levelsQ.GroupBy(s => s.Level).Select(g => new { level = g.Key, count = g.Count() }).ToListAsync();
        var levelDistribution = new {
            advanced = levels.FirstOrDefault(l => l.level == "متقدم")?.count ?? 0,
            intermediate = levels.FirstOrDefault(l => l.level == "متوسط")?.count ?? 0,
            beginner = levels.FirstOrDefault(l => l.level == "مبتدئ")?.count ?? 0
        };

        var totalStudentsCount = totalStudents > 0 ? totalStudents : 1;
        var hifzVelocity = Math.Round((double)weeklyVerses / totalStudentsCount, 1);

        var bestCircleRaw = await _context.Circles.AsNoTracking()
            .Select(c => new
            {
                c.Name,
                TeacherName = c.Teacher != null ? c.Teacher.User.FullName : "—",
                AttendanceRate = c.Students.SelectMany(s => s.Attendances).Any()
                    ? (double)c.Students.SelectMany(s => s.Attendances).Count(a => a.Status == AttendanceStatus.Present) / c.Students.SelectMany(s => s.Attendances).Count() * 100
                    : 0
            })
            .OrderByDescending(c => c.AttendanceRate)
            .FirstOrDefaultAsync();

        var bestCircle = bestCircleRaw != null ? new {
            name = bestCircleRaw.Name,
            teacher = bestCircleRaw.TeacherName,
            attendanceRate = Math.Round(bestCircleRaw.AttendanceRate, 1)
        } : null;

        return Ok(new
        {
            students = totalStudents,
            studentsThisMonth,
            teachers = totalTeachers,
            teachersNewThisMonth,
            circles = totalCircles,
            attendanceToday = $"{attendancePercent}%",
            attendanceLast30 = weeklyRaw.Count > 0
                ? (int)Math.Round(weeklyRaw.Sum(r => r.Present + r.Late) * 100.0 / Math.Max(1, weeklyRaw.Sum(r => r.Total)))
                : 0,
            weeklyAttendance,
            levelDistribution,
            recentHifz,
            hifzVelocity,
            bestCircle
        });
    }

    // GET /api/dashboard/student-summary
    [HttpGet("student-summary")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> GetStudentSummary()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // استعلامات منفصلة للمجموعتين: جمعهما في استعلام واحد يضاعف الصفوف (جلسات × أيام حضور)
        var student = await _context.Students.AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Circle!).ThenInclude(c => c.Teacher!).ThenInclude(t => t.User)
            .Include(s => s.HifzRecords)
            .Include(s => s.Attendances)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (student == null)
            return NotFound(new { message = "لم يُعثر على بيانات الطالب" });

        var attendancePercent = AttendanceScore.Percent(student.Attendances.Select(a => a.Status));

        var hifzProgress = HifzProgressCalculator.Calculate(student.HifzRecords);

        var lastRecord = student.HifzRecords
            .OrderByDescending(r => r.Date)
            .FirstOrDefault();

        const int weeklyGoal = 50;
        var weekStart = DateTime.UtcNow.Date.AddDays(-6);

        // مجموع آيات الحفظ الجديد هذا الأسبوع (استعلام مستقل — لا يعتمد على Take(10))
        var weeklyVerses = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.StudentId == student.Id
                        && r.Type == RecordType.Memorization
                        && r.Date >= weekStart)
            .SumAsync(r => r.VerseCount);

        // آخر سورة محفوظة = ورد المراجعة القادم
        var lastMemRecord = await _context.HifzRecords.AsNoTracking()
            .Where(r => r.StudentId == student.Id && r.Type == RecordType.Memorization)
            .OrderByDescending(r => r.Date)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync();

        // أفضل 3 طلاب في نفس الحلقة حسب النقاط
        // أفضل 3 في الحلقة بنقاط الشهر الحالي — المنافسة شهرية حتى لا تحسمها نقاط القدامى المتراكمة
        object circleTop3 = Array.Empty<object>();
        if (student.CircleId != null)
        {
            var month = await _stars.GetCircleMonthAsync(student.CircleId.Value, StarMonth.Current);
            circleTop3 = (month?.Ranks ?? Array.Empty<RankedStudent>())
                .Where(r => r.Points.Total > 0)
                .Take(3)
                .Select(r => new
                {
                    studentId = r.Points.StudentId,
                    fullName = r.Points.FullName,
                    points = r.Points.Total,
                    isCurrentUser = r.Points.StudentId == student.Id
                })
                .ToList();
        }

        var (rYear, rMonth) = MonthlyHifzRatingService.ResolveMonth(null, null);
        var monthlyRating = await _monthlyRating.GetForStudentAsync(student.Id, rYear, rMonth);

        return Ok(new
        {
            id = student.Id,
            fullName = student.User?.FullName ?? User.Identity?.Name,
            hifzProgress,
            monthlyHifzRating = monthlyRating == null ? null : MonthlyHifzRatingService.ToDto(monthlyRating),
            attendancePercentage = Math.Round(attendancePercent, 1),
            lastEvaluation = lastRecord?.Evaluation ?? "لا يوجد",
            lastSurah = lastRecord != null ? $"{lastRecord.SurahName} ({lastRecord.Verses})" : "—",
            points = student.Points,
            weeklyVerses,
            weeklyGoal,
            circleTop3,
            nextReview = lastMemRecord != null
                ? new
                {
                    date = lastMemRecord.Date.ToString("yyyy-MM-dd"),
                    surah = lastMemRecord.SurahName,
                    toSurah = lastMemRecord.ToSurahName,
                    verses = lastMemRecord.Verses,
                    verseCount = lastMemRecord.VerseCount,
                    evaluation = lastMemRecord.Evaluation
                }
                : null,
            lastMemorization = lastMemRecord != null
                ? new
                {
                    date = lastMemRecord.Date.ToString("yyyy-MM-dd"),
                    surah = lastMemRecord.SurahName,
                    toSurah = lastMemRecord.ToSurahName,
                    verses = lastMemRecord.Verses
                }
                : null,
            teacherName = student.Circle?.Teacher?.User?.FullName ?? "—",
            teacherRating = student.Circle?.Teacher?.AverageRating ?? 0.0,
            circleName = student.Circle?.Name ?? "بدون حلقة",
            badges = student.Badges,
            recentHifz = student.HifzRecords
                                    .OrderByDescending(r => r.Date)
                                    .Select(r => new { Date = r.Date.ToString("yyyy-MM-dd"), r.SurahName, r.Verses, r.Evaluation })
                                    .Take(5),
            teacherNotes = student.HifzRecords
                                    .OrderByDescending(r => r.Date)
                                    .Where(r => !string.IsNullOrEmpty(r.Notes))
                                    .Select(r => new { Date = r.Date.ToString("yyyy-MM-dd"), r.Notes, TeacherName = student.Circle?.Teacher?.User?.FullName ?? "إدارة الحلقة" })
                                    .Take(3)
        });
    }

    // GET /api/dashboard/parent-summary
    [HttpGet("parent-summary")]
    [Authorize(Roles = "Parent")]
    public async Task<IActionResult> GetParentSummary()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var parent = await _context.Parents.AsNoTracking()
            .Include(p => p.Children).ThenInclude(c => c.User)
            .Include(p => p.Children).ThenInclude(c => c.HifzRecords)
            .Include(p => p.Children).ThenInclude(c => c.Attendances)
            .Include(p => p.Children).ThenInclude(c => c.Circle).ThenInclude(ci => ci!.Teacher).ThenInclude(t => t!.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (parent == null)
            return NotFound(new { message = "لم يُعثر على بيانات ولي الأمر" });

        var (rYear, rMonth) = MonthlyHifzRatingService.ResolveMonth(null, null);
        var ratings = await _monthlyRating.GetForStudentsAsync(parent.Children.Select(c => c.Id), rYear, rMonth);

        var today = LibyaTime.Today;
        var weekStart = today.AddDays(-6);
        var childrenData = parent.Children.Select(c =>
        {
            var position = HifzProgressCalculator.CurrentPosition(c.HifzRecords);
            var current = position?.CurrentSurah;
            return new
        {
            c.Id,
            fullName = c.User.FullName,
            circleName = c.Circle?.Name ?? "بدون حلقة",
            teacherName = c.Circle?.Teacher?.User?.FullName,
            progress = HifzProgressCalculator.Calculate(c.HifzRecords),
            memorizedVerses = HifzProgressCalculator.MemorizedVerses(c.HifzRecords),
            memorizedJuz = HifzProgressCalculator.MemorizedJuz(c.HifzRecords),
            // موضع الحفظ الجديد الحالي: السورة التي يحفظ فيها الآن وآخر آية وصل إليها
            currentPosition = position == null ? null : new
            {
                surahName = position.SurahName,
                lastVerse = position.LastVerse,
                verseCount = position.VerseCount,
                surahCompleted = position.SurahCompleted,
                currentSurahName = current?.Name,
                description = position.Describe()
            },
            // آخر الجلسات (حفظ جديد ومراجعة) لعرضها في الصفحة
            recentSessions = c.HifzRecords
                .OrderByDescending(r => r.Date)
                .Take(4)
                .Select(r => new
                {
                    r.Date,
                    type = r.Type.ToString(),
                    r.SurahName,
                    r.ToSurahName,
                    r.Verses,
                    evaluation = r.Evaluation,
                    passed = GradeScale.Parse(r.Evaluation) != SessionGrade.Weak
                })
                .ToList(),
            // حضور آخر 7 أيام (يوم بلا سجل = null)
            weekAttendance = Enumerable.Range(0, 7)
                .Select(i => weekStart.AddDays(i))
                .Select(d => new
                {
                    date = d.ToString("yyyy-MM-dd"),
                    status = c.Attendances.Where(a => a.Date.Date == d).Select(a => a.Status.ToString()).FirstOrDefault()
                })
                .ToList(),
            monthlyHifzRating = ratings.TryGetValue(c.Id, out var mr) ? MonthlyHifzRatingService.ToDto(mr) : null,
            attendance = AttendanceScore.Percent(c.Attendances.Select(a => a.Status)),
            points = c.Points,
            badges = c.Badges,
            lastNote = c.HifzRecords
                            .OrderByDescending(r => r.Date)
                            .FirstOrDefault()?.Notes ?? "لا توجد ملاحظات"
        };
        }).ToList();

        // جلب الفواتير المتأخرة وغير المدفوعة
        var overduePayments = await _context.Payments.AsNoTracking().IgnoreQueryFilters()
            .Include(p => p.Student).ThenInclude(s => s.User)
            .Where(p => p.ParentId == parent.Id && p.Status != PaymentStatus.Paid)
            .Select(p => new
            {
                p.Id,
                studentName = p.Student.User.FullName,
                p.Amount,
                p.Description,
                p.DueDate,
                p.Status,
                isOverdue = p.DueDate < DateTime.UtcNow && p.Status != PaymentStatus.Paid
            })
            .OrderByDescending(p => p.DueDate)
            .ToListAsync();

        return Ok(new
        {
            children = childrenData,
            alerts = overduePayments.Where(p => p.isOverdue).Select(p => new
            {
                message = $"فاتورة متأخرة: {p.Description} للطالب {p.studentName} بمبلغ {p.Amount} د.ل",
                p.Id,
                p.Amount
            })
        });
    }

    // GET /api/dashboard/activities
    [HttpGet("activities")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetActivityFeed()
    {
        // ─── إصلاح عالي: استبدال User.FindFirstValue بالاعتماد على User.IsInRole لدعم المستخدمين ذوي الأدوار المتعددة بأمان ───
        var isTeacher = User.IsInRole("Teacher");
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // النشاطات محفوظة في سجل التدقيق (الإجراء Activity) بدل جدول مستقل
        var query = _context.AuditLogs.AsNoTracking().Where(a => a.Action == AuditAction.Activity);

        if (isTeacher && !User.IsInRole("Admin"))
        {
            var me = userId.ToString();
            query = query.Where(a => a.UserId == me);
        }

        var rows = await query
            .OrderByDescending(a => a.Timestamp)
            .Take(20)
            .Select(a => new { a.UserId, a.EntityName, a.NewValues, a.Timestamp })
            .ToListAsync();

        var actorIds = rows.Select(r => int.TryParse(r.UserId, out var id) ? id : 0).Where(id => id > 0).Distinct().ToList();
        var names = await _context.Users.AsNoTracking()
            .Where(u => actorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        var activities = rows.Select((r, i) =>
        {
            var d = ActivityEntry.ReadDetails(r.NewValues);
            var actor = int.TryParse(r.UserId, out var id) && names.TryGetValue(id, out var n) ? n : string.Empty;
            return new
            {
                Id = i + 1,
                UserName = actor,
                ActivityType = r.EntityName,
                d.Description,
                CreatedAt = r.Timestamp,
                d.Icon,
                d.Color
            };
        }).ToList();

        return Ok(activities);
    }

    // GET /api/dashboard/leaderboard?scope=mine|center
    // متصدرو الشهر الحالي بنقاط الشهر (لا بالرصيد الكلي)، فيبدأ الجميع كل شهر من الصفر ولا يُظلم الطالب الجديد.
    // الإدارة: المركز كاملاً. المحفّظ: طلاب حلقاته افتراضياً، ويمكنه عرض أول عشرة في المركز (معلومة عامة تحفيزية).
    [HttpGet("leaderboard")]
    [Authorize(Roles = "Admin,Teacher")]
    public async Task<IActionResult> GetLeaderboard([FromQuery] string? scope = null)
    {
        var isTeacher = User.IsInRole("Teacher") && !User.IsInRole("Admin");
        var centerWide = !isTeacher || string.Equals(scope, "center", StringComparison.OrdinalIgnoreCase);
        // طلاب المحفّظ (حلقاته الرسمية والإضافية) لتمييزهم في عرض المركز
        var myStudentIds = isTeacher
            ? await StudentQueryHelper.ScopeForUser(_context, User).Select(s => s.Id).ToListAsync()
            : new List<int>();

        var candidates = await (centerWide
                ? _context.Students.AsNoTracking()
                : _context.Students.AsNoTracking().Where(s => myStudentIds.Contains(s.Id)))
            .Select(s => new { s.Id, s.User.FullName })
            .ToListAsync();

        var monthStart = StarMonth.Current;
        var sums = await _stars.SumPointsAsync(candidates.Select(c => c.Id).ToList(), monthStart, StarMonth.EndOf(monthStart));
        var ranked = CircleRanking.Rank(candidates.Select(c =>
            {
                var p = sums.GetValueOrDefault(c.Id);
                return new PeriodPoints(c.Id, c.FullName, p.Hifz, p.Matn, p.Attendance);
            }))
            .Where(r => r.Points.Total > 0)
            .Take(10)
            .ToList();
        var topIds = ranked.Select(r => r.Points.StudentId).ToList();

        var details = await _context.Students.AsNoTracking()
            .Where(s => topIds.Contains(s.Id))
            .Select(s => new
            {
                s.Id,
                circleName = s.Circle != null ? s.Circle.Name : "بدون حلقة",
                totalPoints = s.Points,
                badges = s.Badges,
                attendanceRate = s.Attendances.Any()
                    ? Math.Round((s.Attendances.Count(a => a.Status == AttendanceStatus.Present)
                        + AttendanceScore.LateWeight * s.Attendances.Count(a => a.Status == AttendanceStatus.Late)
                        + AttendanceScore.ExcusedWeight * s.Attendances.Count(a => a.Status == AttendanceStatus.ExcusedAbsence))
                        / (double)s.Attendances.Count * 100, 1)
                    : 0.0,
                HifzRecordsList = s.HifzRecords
                    .Where(r => r.Type == RecordType.Memorization)
                    .Select(r => new { r.SurahName, r.ToSurahName, r.Verses, r.Evaluation })
                    .ToList()
            })
            .ToDictionaryAsync(s => s.Id);

        var leaderboard = ranked.Where(r => details.ContainsKey(r.Points.StudentId)).Select(r =>
        {
            var d = details[r.Points.StudentId];
            return new
            {
                rank = r.Rank,
                studentId = r.Points.StudentId,
                fullName = r.Points.FullName,
                d.circleName,
                // نقاط الشهر هي أساس الترتيب، والرصيد الكلي يُعرض كإنجاز تراكمي
                points = r.Points.Total,
                monthPoints = r.Points.Total,
                d.totalPoints,
                monthLabel = ArabicDate.Month(monthStart),
                d.badges,
                d.attendanceRate,
                isMine = myStudentIds.Contains(r.Points.StudentId),
                hifzProgress = (int)Math.Round(HifzProgressCalculator.Calculate(d.HifzRecordsList.Select(h => new HifzRecord
                {
                    Type = RecordType.Memorization,
                    SurahName = h.SurahName,
                    ToSurahName = h.ToSurahName,
                    Verses = h.Verses,
                    Evaluation = h.Evaluation
                })))
            };
        });

        return Ok(leaderboard);
    }

}