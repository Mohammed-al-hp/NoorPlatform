using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Services;

/// <summary>
/// يحدّث عمود <see cref="Student.Level"/> من سجلات الحفظ — المستوى لا يُدخَل يدوياً.
/// يُستدعى بعد كل إضافة/تعديل/حذف لجلسة تسميع وعند استعادة طالب مؤرشف، ومرة عند تشغيل الخادم لكل الطلاب.
/// العمود محفوظ (لا يُحسب عند كل قراءة) لأن لوحة التحكم والتقارير والفلاتر تجمّع الطلاب حسبه في قاعدة البيانات.
/// </summary>
public static class StudentLevelService
{
    /// <summary>يعيد حساب مستوى الطالب من سجلاته المحفوظة في قاعدة البيانات (لا يستدعي SaveChanges).</summary>
    public static async Task RefreshAsync(NoorDbContext context, Student student)
    {
        var records = await context.HifzRecords.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.StudentId == student.Id && r.Type == RecordType.Memorization)
            .ToListAsync();
        student.Level = HifzProgressCalculator.Level(records);
    }

    /// <summary>يعيد حساب مستوى كل الطلاب ويحفظ ما تغيّر فقط. يعيد عدد الطلاب الذين تغيّر مستواهم.</summary>
    public static async Task<int> RecalculateAllAsync(NoorDbContext context)
    {
        var students = await context.Students.IgnoreQueryFilters().ToListAsync();
        var records = (await context.HifzRecords.IgnoreQueryFilters().AsNoTracking()
                .Where(r => r.Type == RecordType.Memorization)
                .ToListAsync())
            .ToLookup(r => r.StudentId);

        var changed = 0;
        foreach (var s in students)
        {
            var level = HifzProgressCalculator.Level(records[s.Id]);
            if (s.Level == level) continue;
            s.Level = level;
            changed++;
        }
        if (changed > 0) await context.SaveChangesAsync();
        return changed;
    }
}
