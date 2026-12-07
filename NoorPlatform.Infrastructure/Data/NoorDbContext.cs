using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;

namespace NoorPlatform.Infrastructure.Data;

/// <summary>
/// من ASP.NET Identity نستخدم جدول المستخدمين وحده (AspNetUsers): الدور عمود في المستخدم نفسه
/// (User.Role) ويُقرأ منه في التوكن، فلا حاجة لجداول الأدوار والـ Claims والدخول الخارجي والـ Tokens.
/// </summary>
public class NoorDbContext : IdentityUserContext<User, int>
{
    public NoorDbContext(DbContextOptions<NoorDbContext> options) : base(options) { }

    /// <summary>يسجّل نشاطاً للوحة التحكم صفاً في سجل التدقيق.</summary>
    public void AddActivity(ActivityEntry activity) => AuditLogs.Add(activity.ToAuditLog());

    public DbSet<Student> Students => Set<Student>();
    /// <summary>المحفّظون غير المؤرشفين: حسابات بدور Teacher (لا جدول مستقل لهم).</summary>
    public IQueryable<User> Teachers => Users.Where(u => u.Role == UserRole.Teacher && !u.IsArchived);
    /// <summary>كل المحفّظين بمن فيهم المؤرشفون.</summary>
    public IQueryable<User> AllTeachers => Users.Where(u => u.Role == UserRole.Teacher);
    /// <summary>أولياء الأمور غير المؤرشفين: حسابات بدور Parent (لا جدول مستقل لهم).</summary>
    public IQueryable<User> Parents => Users.Where(u => u.Role == UserRole.Parent && !u.IsArchived);
    /// <summary>كل أولياء الأمور بمن فيهم المؤرشفون.</summary>
    public IQueryable<User> AllParents => Users.Where(u => u.Role == UserRole.Parent);
    public DbSet<Circle> Circles => Set<Circle>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<HifzRecord> HifzRecords => Set<HifzRecord>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<LibraryItem> LibraryItems => Set<LibraryItem>();
    public DbSet<WaitingListEntry> WaitingListEntries => Set<WaitingListEntry>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<CircleEnrollment> CircleEnrollments => Set<CircleEnrollment>();
    public DbSet<OralExamSession> OralExamSessions => Set<OralExamSession>();
    public DbSet<MatnRecord> MatnRecords => Set<MatnRecord>();
    public DbSet<StudentMonthlyTarget> StudentMonthlyTargets => Set<StudentMonthlyTarget>();
    /// <summary>فترات التقييم: صفوف من نوع PeriodDefinition في جدول التقييمات.</summary>
    public DbSet<EvaluationPeriod> EvaluationPeriods => Set<EvaluationPeriod>();
    public DbSet<StudentPeriodEvaluation> StudentPeriodEvaluations => Set<StudentPeriodEvaluation>();
    public DbSet<DressRecord> DressRecords => Set<DressRecord>();
    public DbSet<PrayerDailyLog> PrayerDailyLogs => Set<PrayerDailyLog>();
    public DbSet<ParentHomeFeedback> ParentHomeFeedbacks => Set<ParentHomeFeedback>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<MonthlyParentReport> MonthlyParentReports => Set<MonthlyParentReport>();
    public DbSet<CircleStarAward> CircleStarAwards => Set<CircleStarAward>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // جداول Identity غير المستخدمة: لا تُنشأ في قاعدة البيانات
        modelBuilder.Ignore<IdentityUserClaim<int>>();
        modelBuilder.Ignore<IdentityUserLogin<int>>();
        modelBuilder.Ignore<IdentityUserToken<int>>();

        // ─── الطلاب وقائمة الانتظار في جدول واحد (TPH) ───
        modelBuilder.Entity<StudentRecord>(e =>
        {
            e.ToTable("Students");
            e.HasDiscriminator<string>("StudentType")
                .HasValue<Student>("Student")
                .HasValue<WaitingListEntry>("WaitingList");
            e.Property("StudentType").HasMaxLength(12);
            // 🟢 فلتر الأرشفة العام (الحذف الناعم) — على أساس التسلسل كما يتطلب TPH
            e.HasQueryFilter(s => !s.IsDeleted);
            e.HasIndex(s => s.IsDeleted).HasDatabaseName("IX_Student_IsDeleted");
        });

        // الأعمدة المشتركة بين الطالب والمتقدّم في قائمة الانتظار
        modelBuilder.Entity<Student>(e =>
        {
            e.Property(s => s.StudentPhone).HasMaxLength(450).HasColumnName("StudentPhone");
            e.Property(s => s.GuardianName).HasColumnName("GuardianName");
            e.Property(s => s.ParentPhone).HasColumnName("ParentPhone");
            e.Property(s => s.Level).HasColumnName("Level");
            e.Property(s => s.CircleId).HasColumnName("CircleId");
            e.Property(s => s.RegistrationDate).HasColumnName("RegistrationDate");
            e.Property(s => s.CreatedAt).HasColumnName("CreatedAt");
        });
        modelBuilder.Entity<WaitingListEntry>(e =>
        {
            e.Property(w => w.Phone).HasMaxLength(450).HasColumnName("StudentPhone");
            e.Property(w => w.ParentName).HasColumnName("GuardianName");
            e.Property(w => w.ParentPhone).HasColumnName("ParentPhone");
            e.Property(w => w.RequestedLevel).HasColumnName("Level");
            e.Property(w => w.PreferredCircleId).HasColumnName("CircleId");
            e.Property(w => w.RegistrationDate).HasColumnName("RegistrationDate");
            e.Property(w => w.CreatedAt).HasColumnName("CreatedAt");
            e.Property(w => w.Notes).HasColumnName("Notes");
        });
        // ⚡ Performance Indexes
        modelBuilder.Entity<Student>()
            .HasIndex(s => s.ParentId)
            .HasDatabaseName("IX_Student_ParentId");

        modelBuilder.Entity<Attendance>()
            .HasIndex(a => a.Date)
            .HasDatabaseName("IX_Attendance_Date");

        // ─── المعاملات المالية: الرسوم (إيراد) والمصروفات في جدول واحد (TPH) ───
        modelBuilder.Entity<FinancialTransaction>(e =>
        {
            e.ToTable("FinancialTransactions");
            e.HasDiscriminator<string>("Direction")
                .HasValue<Payment>("Income")
                .HasValue<Expense>("Expense");
            e.Property("Direction").HasMaxLength(10);
            e.Property(t => t.Amount).HasPrecision(18, 2);
        });
        // التاريخ عمود مشترك: تاريخ الاستحقاق للرسوم، وتاريخ الصرف للمصروف
        modelBuilder.Entity<Payment>().Property(p => p.DueDate).HasColumnName("Date");
        modelBuilder.Entity<Expense>().Property(e => e.Date).HasColumnName("Date");

        modelBuilder.Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Expense>()
            .Property(e => e.Category)
            .HasConversion<string>()
            .HasMaxLength(30);

        // سجل التدقيق صف في جدول التواصل والسجلات: الإجراء في Kind والوقت في CreatedAt
        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(a => a.Action).HasConversion<string>().HasMaxLength(30).HasColumnName("Kind");
            e.Property(a => a.Timestamp).HasColumnName("CreatedAt");
            e.Property(a => a.UserId).HasMaxLength(450).HasColumnName("ActorId");
            e.Property(a => a.EntityName).HasMaxLength(100);
            e.Property(a => a.EntityId).HasMaxLength(100);
        });

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Student)
            .WithMany()
            .HasForeignKey(p => p.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Parent)
            .WithMany()
            .HasForeignKey(p => p.ParentId)
            .OnDelete(DeleteBehavior.NoAction);

        // ─────────────────────────────────────────────
        // العلاقات
        // ─────────────────────────────────────────────

        modelBuilder.Entity<Student>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            // Restrict بدل Cascade لحماية البيانات التاريخية
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Circle>()
            .HasOne(c => c.Teacher)
            .WithMany(t => t.Circles)
            .HasForeignKey(c => c.TeacherId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Student>()
            .HasOne(s => s.Circle)
            .WithMany(c => c.Students)
            .HasForeignKey(s => s.CircleId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Student>()
            .HasOne(s => s.Parent)
            .WithMany(p => p.Children)
            .HasForeignKey(s => s.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HifzRecord>()
            .HasOne(h => h.Student)
            .WithMany(s => s.HifzRecords)
            .HasForeignKey(h => h.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.Student)
            .WithMany(s => s.Attendances)
            .HasForeignKey(a => a.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Expense>()
            .HasOne(e => e.RecordedByUser)
            .WithMany()
            .HasForeignKey(e => e.RecordedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<LibraryItem>()
            .HasOne(l => l.UploadedByUser)
            .WithMany()
            .HasForeignKey(l => l.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LibraryItem>()
            .HasOne(l => l.Circle)
            .WithMany()
            .HasForeignKey(l => l.CircleId)
            .OnDelete(DeleteBehavior.SetNull);
            
        modelBuilder.Entity<Message>()
            .HasOne(m => m.SenderUser)
            .WithMany()
            .HasForeignKey(m => m.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.RecipientTeacher)
            .WithMany()
            .HasForeignKey(m => m.RecipientTeacherId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.ParentMessage)
            .WithMany()
            .HasForeignKey(m => m.ParentMessageId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Message>()
            .HasIndex(m => m.CreatedAt)
            .HasDatabaseName("IX_Message_CreatedAt");

        // طلب الإذن: يبقى الطلب في السجل حتى لو أُرشف الطالب لاحقاً
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Student)
            .WithMany()
            .HasForeignKey(m => m.StudentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Message>().Property(m => m.Kind).HasConversion<string>().HasMaxLength(30).HasColumnName("Kind");
        modelBuilder.Entity<Message>().Property(m => m.LeaveStatus).HasConversion<string>().HasMaxLength(20).HasColumnName("Status");
        // أعمدة مشتركة مع الإشعارات والإعلانات والتقارير في جدول التواصل الواحد
        modelBuilder.Entity<Message>(e =>
        {
            e.Property(m => m.SenderUserId).HasColumnName("SenderUserId");
            e.Property(m => m.RecipientUserId).HasColumnName("RecipientUserId");
            e.Property(m => m.StudentId).HasColumnName("StudentId");
            e.Property(m => m.Content).HasColumnName("Content");
            e.Property(m => m.IsRead).HasColumnName("IsRead");
            e.Property(m => m.CreatedAt).HasColumnName("CreatedAt");
        });


        // ─────────────────────────────────────────────
        // Indexes — لتسريع الاستعلامات الشائعة
        // ─────────────────────────────────────────────

        // الحضور: سجل واحد فقط لكل (طالب، يوم، حلقة). HasFilter(null) يجعل SQL Server يعامل
        // CircleId = NULL كقيمة واحدة فيمنع تكرار سجل «بدون حلقة» أيضاً. يغطي أيضاً البحث بالطالب والتاريخ.
        modelBuilder.Entity<Attendance>()
            .HasIndex(a => new { a.StudentId, a.Date, a.CircleId })
            .IsUnique()
            .HasFilter(null)
            .HasDatabaseName("UX_Attendance_Student_Date_Circle");

        modelBuilder.Entity<Message>()
            .HasOne(m => m.RecipientUser)
            .WithMany()
            .HasForeignKey(m => m.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // المحفّظ ناشر الإعلان هو «المرسل» في جدول التواصل (فارغ = إعلان الإدارة)
        modelBuilder.Entity<Announcement>()
            .HasOne(a => a.Teacher)
            .WithMany()
            .HasForeignKey(a => a.TeacherId)
            .OnDelete(DeleteBehavior.Restrict); // مثل مرسل الرسالة: قيد واحد على العمود المشترك


        // الطلاب: بحث متكرر بالحلقة
        modelBuilder.Entity<Student>()
            .HasIndex(s => s.CircleId)
            .HasDatabaseName("IX_Student_CircleId");

        modelBuilder.Entity<WaitingListEntry>()
            .HasIndex(w => w.RegistrationDate)
            .HasDatabaseName("IX_WaitingList_RegistrationDate");

        modelBuilder.Entity<WaitingListEntry>()
            .HasIndex(w => w.Phone)
            .HasDatabaseName("IX_WaitingList_Phone");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.PhoneNumber)
            .HasDatabaseName("IX_User_PhoneNumber");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.UserName)
            .HasDatabaseName("IX_User_UserName");

        modelBuilder.Entity<Payment>()
            .HasIndex(p => new { p.ParentId, p.Status })
            .HasDatabaseName("IX_Payment_ParentId_Status");

        modelBuilder.Entity<Payment>()
            .HasIndex(p => p.DueDate)
            .HasDatabaseName("IX_Finance_Date"); // يغطي تاريخ الرسوم والمصروفات (عمود مشترك)

        modelBuilder.Entity<Circle>()
            .HasIndex(c => c.TeacherId)
            .HasDatabaseName("IX_Circle_TeacherId");

        modelBuilder.Entity<LibraryItem>()
            .HasIndex(l => l.CreatedAt)
            .HasDatabaseName("IX_LibraryItem_CreatedAt");

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => new { a.Action, a.Timestamp })
            .HasDatabaseName("IX_Messages_Audit_Kind_Created");

        // ─── حلقات إضافية + تسجيل الطلاب ───
        modelBuilder.Entity<Circle>()
            .HasOne(c => c.ParentCircle)
            .WithMany()
            .HasForeignKey(c => c.ParentCircleId)
            .OnDelete(DeleteBehavior.Restrict);

        // ─── الحلقات وتسجيلات الحلقات الإضافية في جدول واحد (TPH) ───
        modelBuilder.Entity<CircleRecord>(e =>
        {
            e.ToTable("Circles");
            e.HasDiscriminator<string>("RowType")
                .HasValue<Circle>("Circle")
                .HasValue<CircleEnrollment>("Enrollment");
            e.Property("RowType").HasMaxLength(12);
        });

        // التسجيل يشير إلى صف الحلقة في الجدول نفسه. الحذف يتم في الكود (حذف الحلقة يحذف تسجيلاتها)
        // لأن SQL Server يمنع الحذف المتتابع داخل الجدول نفسه، والطلاب لا يُحذفون نهائياً (أرشفة)
        modelBuilder.Entity<CircleEnrollment>()
            .HasOne(e => e.Circle)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CircleId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<CircleEnrollment>()
            .HasOne(e => e.Student)
            .WithMany(s => s.ExtraEnrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<CircleEnrollment>()
            .HasIndex(e => new { e.CircleId, e.StudentId })
            .IsUnique()
            .HasFilter("[RowType] = N'Enrollment'")
            .HasDatabaseName("IX_CircleEnrollment_Circle_Student");

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.Circle)
            .WithMany()
            .HasForeignKey(a => a.CircleId)
            .OnDelete(DeleteBehavior.SetNull);

        // ─── اختبارات شفوية ───
        modelBuilder.Entity<OralExamSession>()
            .HasOne(s => s.Student)
            .WithMany(st => st.OralExamSessions)
            .HasForeignKey(s => s.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OralExamSession>()
            .HasOne(s => s.Circle)
            .WithMany()
            .HasForeignKey(s => s.CircleId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<OralExamSession>()
            .Property(s => s.Kind)
            .HasConversion<string>()
            .HasMaxLength(30);

        // الأسئلة عمود JSON داخل صف الجلسة بدل جدول مستقل
        modelBuilder.Entity<OralExamSession>()
            .OwnsMany(s => s.Questions, q => q.ToJson("QuestionsJson"));

        // التقدير يشارك عمود Evaluation مع الحفظ والمتن
        modelBuilder.Entity<OralExamSession>()
            .Property(s => s.OverallGrade)
            .HasColumnName("Evaluation");

        // ─── متون ───
        modelBuilder.Entity<MatnRecord>()
            .HasOne(m => m.Student)
            .WithMany(s => s.MatnRecords)
            .HasForeignKey(m => m.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // ─── سجلات التسميع الثلاثة في جدول واحد (TPH) ───
        modelBuilder.Entity<RecitationRecord>(e =>
        {
            e.ToTable("HifzRecords");
            e.HasDiscriminator<string>("RecordKind")
                .HasValue<HifzRecord>("Hifz")
                .HasValue<MatnRecord>("Matn")
                .HasValue<OralExamSession>("OralExam");
            e.Property("RecordKind").HasMaxLength(10);
            e.HasIndex(r => new { r.StudentId, r.Date }).HasDatabaseName("IX_HifzRecord_StudentId_Date");
        });

        // الأعمدة المشتركة بين الأنواع الثلاثة: عمود واحد لكل معنى
        modelBuilder.Entity<HifzRecord>(e =>
        {
            e.Property(h => h.Type).HasColumnName("Type");
            e.Property(h => h.Evaluation).HasColumnName("Evaluation");
            e.Property(h => h.Notes).HasColumnName("Notes");
            e.Property(h => h.PointsAwarded).HasColumnName("PointsAwarded");
        });
        modelBuilder.Entity<MatnRecord>(e =>
        {
            e.Property(m => m.Type).HasColumnName("Type");
            e.Property(m => m.Evaluation).HasColumnName("Evaluation");
            e.Property(m => m.Notes).HasColumnName("Notes");
            e.Property(m => m.PointsAwarded).HasColumnName("PointsAwarded");
            e.Property(m => m.RecordedByUserId).HasColumnName("RecordedByUserId");
        });
        modelBuilder.Entity<OralExamSession>(e =>
        {
            e.Property(s => s.Notes).HasColumnName("Notes");
            e.Property(s => s.RecordedByUserId).HasColumnName("RecordedByUserId");
        });


        // ─── تقييمات الطالب الستة في جدول واحد (TPH) ───
        modelBuilder.Entity<EvaluationRecord>(e =>
        {
            e.ToTable("StudentEvaluations");
            e.HasDiscriminator<string>("EvaluationKind")
                .HasValue<DressRecord>("Dress")
                .HasValue<PrayerDailyLog>("Prayer")
                .HasValue<ParentHomeFeedback>("ParentHome")
                .HasValue<StudentMonthlyTarget>("MonthlyTarget")
                .HasValue<StudentPeriodEvaluation>("Period")
                .HasValue<EvaluationPeriod>("PeriodDefinition")
                .HasValue<CircleStarAward>("CircleStar");
            e.Property("EvaluationKind").HasMaxLength(20);
        });

        // الأعمدة المشتركة: التاريخ، الدرجة، التقدير، الملاحظات، من سجّل ومتى
        modelBuilder.Entity<DressRecord>(e =>
        {
            e.Property(d => d.Date).HasColumnName("Date");
            e.Property(d => d.ScoreOutOf10).HasColumnName("Score");
            e.Property(d => d.Note).HasColumnName("Notes");
            e.Property(d => d.RecordedByUserId).HasColumnName("RecordedByUserId");
            e.HasOne(d => d.Student).WithMany(s => s.DressRecords).HasForeignKey(d => d.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(d => new { d.StudentId, d.Date }).IsUnique()
                .HasFilter("[EvaluationKind] = N'Dress'").HasDatabaseName("UX_Eval_Dress_Student_Date");
        });

        modelBuilder.Entity<PrayerDailyLog>(e =>
        {
            e.Property(p => p.Date).HasColumnName("Date");
            e.Property(p => p.StudentNote).HasColumnName("Notes");
            e.Property(p => p.SubmittedAt).HasColumnName("RecordedAt");
            // الصلوات الخمس عمود JSON في سجل اليوم بدل جدول مستقل
            e.OwnsMany(p => p.Entries, en => en.ToJson("EntriesJson"));
            e.HasOne(p => p.Student).WithMany(s => s.PrayerLogs).HasForeignKey(p => p.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => new { p.StudentId, p.Date }).IsUnique()
                .HasFilter("[EvaluationKind] = N'Prayer'").HasDatabaseName("UX_Eval_Prayer_Student_Date");
        });

        modelBuilder.Entity<ParentHomeFeedback>(e =>
        {
            e.Property(f => f.WeekStartDate).HasColumnName("Date");
            e.Property(f => f.Rating).HasConversion<string>().HasMaxLength(50).HasColumnName("Grade");
            e.Property(f => f.Notes).HasColumnName("Notes");
            e.Property(f => f.SubmittedAt).HasColumnName("RecordedAt");
            e.HasOne(f => f.Student).WithMany(s => s.ParentHomeFeedbacks).HasForeignKey(f => f.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Parent).WithMany().HasForeignKey(f => f.ParentId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(f => new { f.StudentId, f.WeekStartDate }).IsUnique()
                .HasFilter("[EvaluationKind] = N'ParentHome'").HasDatabaseName("UX_Eval_ParentHome_Student_Week");
        });

        modelBuilder.Entity<StudentMonthlyTarget>(e =>
        {
            e.Property(t => t.ProgressScoreOutOf10).HasColumnName("Score");
            e.Property(t => t.Notes).HasColumnName("Notes");
            e.Property(t => t.SetByUserId).HasColumnName("RecordedByUserId");
            e.Property(t => t.UpdatedAt).HasColumnName("RecordedAt");
            e.HasOne(t => t.Student).WithMany(s => s.MonthlyTargets).HasForeignKey(t => t.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(t => new { t.StudentId, t.Year, t.Month }).IsUnique()
                .HasFilter("[EvaluationKind] = N'MonthlyTarget'").HasDatabaseName("UX_Eval_MonthlyTarget_Student_Month");
        });

        // ─── فترات التقييم ───
        // الفترة نفسها صف في جدول التقييمات (PeriodDefinition): الاسم وتاريخ النهاية عمودان خاصان بها
        modelBuilder.Entity<EvaluationPeriod>(e =>
        {
            e.Property(p => p.StartDate).HasColumnName("Date");
            e.Property(p => p.Notes).HasColumnName("Notes");
            e.Property(p => p.CreatedAt).HasColumnName("RecordedAt");
            e.Property(p => p.CircleId).HasColumnName("CircleId");
            e.Property(p => p.Name).HasMaxLength(200);
            e.HasOne(p => p.Circle).WithMany().HasForeignKey(p => p.CircleId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<StudentPeriodEvaluation>(e =>
        {
            e.Property(x => x.OverallScore).HasColumnName("Score");
            e.Property(x => x.GradeLabel).HasMaxLength(50).HasColumnName("Grade");
            e.Property(x => x.SheikhNotes).HasColumnName("Notes");
            e.Property(x => x.EvaluatedByUserId).HasColumnName("RecordedByUserId");
            e.Property(x => x.EvaluatedAt).HasColumnName("RecordedAt");
            e.HasOne(x => x.Period).WithMany(p => p.StudentEvaluations).HasForeignKey(x => x.PeriodId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PeriodId, x.StudentId }).IsUnique()
                .HasFilter("[EvaluationKind] = N'Period'").HasDatabaseName("UX_Eval_Period_Student");
        });

        // نجم الشهر: مكافأة واحدة لكل حلقة في كل شهر
        modelBuilder.Entity<CircleStarAward>(e =>
        {
            e.Property(a => a.MonthStart).HasColumnName("Date");
            e.Property(a => a.CircleId).HasColumnName("CircleId");
            e.Property(a => a.Reward).HasMaxLength(200);
            e.Property(a => a.AwardedByUserId).HasColumnName("RecordedByUserId");
            e.Property(a => a.AwardedAt).HasColumnName("RecordedAt");
            e.HasOne(a => a.Circle).WithMany().HasForeignKey(a => a.CircleId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.AwardedByUser).WithMany().HasForeignKey(a => a.AwardedByUserId).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(a => new { a.CircleId, a.MonthStart }).IsUnique()
                .HasFilter("[EvaluationKind] = N'CircleStar'").HasDatabaseName("UX_Eval_CircleStar_Circle_Month");
        });


        modelBuilder.Entity<WaitingListEntry>()
            .HasOne(e => e.PreferredCircle)
            .WithMany()
            .HasForeignKey(e => e.PreferredCircleId)
            .OnDelete(DeleteBehavior.SetNull);

        // ─── الإشعارات داخل التطبيق: القراءة دائماً بالمستخدم ثم الأحدث ───
        // ─── الإشعارات والإعلانات والتقارير الشهرية في جدول واحد (TPH) ───
        // ─── جدول التواصل الواحد (Messages): رسائل، إشعارات، إعلانات، تقارير شهرية (TPH) ───
        modelBuilder.Entity<CommunicationRecord>(e =>
        {
            e.ToTable("Messages");
            e.HasDiscriminator<string>("EntryType")
                .HasValue<Message>("Message")
                .HasValue<UserNotification>("Notification")
                .HasValue<Announcement>("Announcement")
                .HasValue<MonthlyParentReport>("MonthlyReport")
                .HasValue<AuditLog>("Audit");
            e.Property("EntryType").HasMaxLength(20);
        });
        // وقت الإنشاء عمود مشترك مع الرسائل
        modelBuilder.Entity<Notification>().Property(n => n.CreatedAt).HasColumnName("CreatedAt");

        // العنوان والنص والمرسل أعمدة مشتركة
        modelBuilder.Entity<Announcement>(e =>
        {
            e.Property(a => a.Title).HasColumnName("Title");
            e.Property(a => a.Content).HasColumnName("Content");
            e.Property(a => a.TeacherId).HasColumnName("SenderUserId");
        });

        modelBuilder.Entity<UserNotification>(e =>
        {
            e.Property(n => n.Kind).HasMaxLength(30).HasColumnName("Kind");
            e.Property(n => n.Title).HasColumnName("Title");
            e.Property(n => n.Body).HasColumnName("Content");
            e.Property(n => n.StudentId).HasColumnName("StudentId");
            e.Property(n => n.UserId).HasColumnName("RecipientUserId");
            e.Property(n => n.IsRead).HasColumnName("IsRead");
            e.Property(n => n.Link).HasMaxLength(100);
            e.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt }).HasDatabaseName("IX_Messages_Recipient_Read_Created");
            // المستخدمون لا يُحذفون نهائياً (أرشفة)، والعمود مشترك مع مستلم الرسالة (Restrict)
            e.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        // ─── سجل التقارير الشهرية لأولياء الأمور: تقرير واحد تلقائي لكل طالب وشهر ───
        modelBuilder.Entity<MonthlyParentReport>(e =>
        {
            e.Property(r => r.Phone).HasMaxLength(30);
            e.Property(r => r.Status).HasMaxLength(20).HasColumnName("Status");
            e.Property(r => r.Trigger).HasMaxLength(10);
            e.Property(r => r.Content).HasColumnName("Content");
            e.Property(r => r.StudentId).HasColumnName("StudentId");
            e.Property(r => r.SentByUserId).HasColumnName("SenderUserId");
            e.HasIndex(r => new { r.StudentId, r.Year, r.Month }).HasDatabaseName("IX_MonthlyParentReport_Student_Month");
            // الطلاب لا يُحذفون نهائياً (أرشفة)، والعمود مشترك مع طالب طلب الإذن (NoAction)
            e.HasOne(r => r.Student).WithMany().HasForeignKey(r => r.StudentId).OnDelete(DeleteBehavior.NoAction);
        });

        // ─── المزامنة دون اتصال: معرّف العملية فريد عند وجوده ───
        modelBuilder.Entity<HifzRecord>()
            .Property(h => h.ClientRequestId).HasMaxLength(64);
        modelBuilder.Entity<HifzRecord>()
            .HasIndex(h => h.ClientRequestId)
            .IsUnique()
            .HasFilter("[ClientRequestId] IS NOT NULL")
            .HasDatabaseName("IX_HifzRecord_ClientRequestId");
    }
}
