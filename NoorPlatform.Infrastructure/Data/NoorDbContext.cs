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
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Parent> Parents => Set<Parent>();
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
    public DbSet<EvaluationPeriod> EvaluationPeriods => Set<EvaluationPeriod>();
    public DbSet<StudentPeriodEvaluation> StudentPeriodEvaluations => Set<StudentPeriodEvaluation>();
    public DbSet<DressRecord> DressRecords => Set<DressRecord>();
    public DbSet<PrayerDailyLog> PrayerDailyLogs => Set<PrayerDailyLog>();
    public DbSet<PrayerEntry> PrayerEntries => Set<PrayerEntry>();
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

        // 🟢 Global Query Filter for Soft Delete
        modelBuilder.Entity<Student>()
            .HasIndex(s => s.IsDeleted)
            .HasDatabaseName("IX_Student_IsDeleted");

        modelBuilder.Entity<Student>().HasQueryFilter(s => !s.IsDeleted);
        modelBuilder.Entity<Teacher>().HasQueryFilter(t => !t.IsDeleted);
        modelBuilder.Entity<Parent>().HasQueryFilter(p => !p.IsDeleted);
        // ⚡ Performance Indexes
        modelBuilder.Entity<Student>()
            .HasIndex(s => s.ParentId)
            .HasDatabaseName("IX_Student_ParentId");

        modelBuilder.Entity<Attendance>()
            .HasIndex(a => a.Date)
            .HasDatabaseName("IX_Attendance_Date");

        modelBuilder.Entity<Payment>()
            .Property(p => p.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Expense>()
            .Property(e => e.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Expense>()
            .Property(e => e.Category)
            .HasConversion<string>()
            .HasMaxLength(30);

        modelBuilder.Entity<AuditLog>()
            .Property(a => a.Action)
            .HasConversion<string>();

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

        modelBuilder.Entity<Teacher>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Parent>()
            .HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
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
        modelBuilder.Entity<Message>().Property(m => m.Kind).HasConversion<string>().HasMaxLength(20).HasDefaultValue(MessageKind.General);
        modelBuilder.Entity<Message>().Property(m => m.LeaveStatus).HasConversion<string>().HasMaxLength(20);

        // نجم الشهر: مكافأة واحدة لكل حلقة في كل شهر
        modelBuilder.Entity<CircleStarAward>(e =>
        {
            e.Property(a => a.Reward).HasMaxLength(200);
            e.HasIndex(a => new { a.CircleId, a.MonthStart }).IsUnique().HasDatabaseName("UX_CircleStarAward_Circle_Month");
            e.HasIndex(a => a.StudentId).HasDatabaseName("IX_CircleStarAward_Student");
            // تكريم الطالب المؤرشف يختفي معه، كبقية سجلاته
            e.HasQueryFilter(a => !a.Student.IsDeleted);
            e.HasOne(a => a.Circle).WithMany().HasForeignKey(a => a.CircleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(a => a.AwardedByUser).WithMany().HasForeignKey(a => a.AwardedByUserId).OnDelete(DeleteBehavior.NoAction);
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

        modelBuilder.Entity<Announcement>()
            .HasOne(a => a.Teacher)
            .WithMany()
            .HasForeignKey(a => a.TeacherId)
            .OnDelete(DeleteBehavior.SetNull);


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
            .HasDatabaseName("IX_Payment_DueDate");

        modelBuilder.Entity<Circle>()
            .HasIndex(c => c.TeacherId)
            .HasDatabaseName("IX_Circle_TeacherId");

        modelBuilder.Entity<LibraryItem>()
            .HasIndex(l => l.CreatedAt)
            .HasDatabaseName("IX_LibraryItem_CreatedAt");

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => new { a.Action, a.Timestamp })
            .HasDatabaseName("IX_AuditLog_Action_Timestamp");

        modelBuilder.Entity<Expense>()
            .HasIndex(e => e.Date)
            .HasDatabaseName("IX_Expense_Date");

        // ─── حلقات إضافية + تسجيل الطلاب ───
        modelBuilder.Entity<Circle>()
            .HasOne(c => c.ParentCircle)
            .WithMany()
            .HasForeignKey(c => c.ParentCircleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CircleEnrollment>()
            .HasOne(e => e.Circle)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CircleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CircleEnrollment>()
            .HasOne(e => e.Student)
            .WithMany(s => s.ExtraEnrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CircleEnrollment>()
            .HasIndex(e => new { e.CircleId, e.StudentId })
            .IsUnique()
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


        modelBuilder.Entity<StudentMonthlyTarget>()
            .HasOne(t => t.Student)
            .WithMany(s => s.MonthlyTargets)
            .HasForeignKey(t => t.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StudentMonthlyTarget>()
            .HasIndex(t => new { t.StudentId, t.Year, t.Month })
            .IsUnique()
            .HasDatabaseName("IX_MonthlyTarget_Student_YearMonth");

        // ─── فترات التقييم ───
        modelBuilder.Entity<EvaluationPeriod>()
            .HasOne(p => p.Circle)
            .WithMany()
            .HasForeignKey(p => p.CircleId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<StudentPeriodEvaluation>()
            .HasOne(e => e.Period)
            .WithMany(p => p.StudentEvaluations)
            .HasForeignKey(e => e.PeriodId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StudentPeriodEvaluation>()
            .HasOne(e => e.Student)
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StudentPeriodEvaluation>()
            .HasIndex(e => new { e.PeriodId, e.StudentId })
            .IsUnique()
            .HasDatabaseName("IX_PeriodEval_Period_Student");

        // ─── لباس + صلاة + ولي الأمر ───
        modelBuilder.Entity<DressRecord>()
            .HasOne(d => d.Student)
            .WithMany(s => s.DressRecords)
            .HasForeignKey(d => d.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<DressRecord>()
            .HasIndex(d => new { d.StudentId, d.Date })
            .IsUnique()
            .HasDatabaseName("IX_Dress_Student_Date");

        modelBuilder.Entity<PrayerDailyLog>()
            .HasOne(p => p.Student)
            .WithMany(s => s.PrayerLogs)
            .HasForeignKey(p => p.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PrayerDailyLog>()
            .HasIndex(p => new { p.StudentId, p.Date })
            .IsUnique()
            .HasDatabaseName("IX_Prayer_Student_Date");

        modelBuilder.Entity<PrayerEntry>()
            .HasOne(e => e.PrayerDailyLog)
            .WithMany(l => l.Entries)
            .HasForeignKey(e => e.PrayerDailyLogId)
            .OnDelete(DeleteBehavior.Cascade);

        // سجل واحد لكل صلاة في يوم الطالب
        modelBuilder.Entity<PrayerEntry>()
            .HasIndex(e => new { e.PrayerDailyLogId, e.Prayer })
            .IsUnique()
            .HasDatabaseName("IX_PrayerEntry_Log_Prayer");

        modelBuilder.Entity<WaitingListEntry>()
            .HasOne(e => e.PreferredCircle)
            .WithMany()
            .HasForeignKey(e => e.PreferredCircleId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ParentHomeFeedback>()
            .HasOne(f => f.Student)
            .WithMany(s => s.ParentHomeFeedbacks)
            .HasForeignKey(f => f.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ParentHomeFeedback>()
            .HasOne(f => f.Parent)
            .WithMany()
            .HasForeignKey(f => f.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ParentHomeFeedback>()
            .Property(f => f.Rating)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<ParentHomeFeedback>()
            .HasIndex(f => new { f.StudentId, f.WeekStartDate })
            .IsUnique()
            .HasDatabaseName("IX_ParentHome_Student_Week");
        // ─── الإشعارات داخل التطبيق: القراءة دائماً بالمستخدم ثم الأحدث ───
        modelBuilder.Entity<UserNotification>(e =>
        {
            e.Property(n => n.Kind).HasMaxLength(30);
            e.Property(n => n.Title).HasMaxLength(150);
            e.Property(n => n.Body).HasMaxLength(1000);
            e.Property(n => n.Link).HasMaxLength(100);
            e.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt }).HasDatabaseName("IX_UserNotification_User_Read_Created");
            e.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // ─── سجل التقارير الشهرية لأولياء الأمور: تقرير واحد تلقائي لكل طالب وشهر ───
        modelBuilder.Entity<MonthlyParentReport>(e =>
        {
            e.Property(r => r.Phone).HasMaxLength(30);
            e.Property(r => r.Status).HasMaxLength(20);
            e.Property(r => r.Trigger).HasMaxLength(10);
            e.Property(r => r.Content).HasMaxLength(4000);
            e.HasIndex(r => new { r.StudentId, r.Year, r.Month }).HasDatabaseName("IX_MonthlyParentReport_Student_Month");
            e.HasOne(r => r.Student).WithMany().HasForeignKey(r => r.StudentId).OnDelete(DeleteBehavior.Cascade);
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
