using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Services;

public sealed record CircleMonth(
    int CircleId,
    string CircleName,
    DateTime MonthStart,
    IReadOnlyList<RankedStudent> Ranks,
    IReadOnlyList<RankedStudent> Stars,
    CircleStarAward? Award);

/// <summary>
/// نقاط الشهر لطلاب الحلقة تُجمع من النقاط المحفوظة في السجلات نفسها (الحضور والتسميع والمتن)،
/// فلا يحتاج جدولاً أو حقلاً إضافياً، وتبقى متسقة مع أي تعديل أو حذف لسجل.
/// </summary>
public class CircleStarService
{
    private readonly NoorDbContext _db;

    public CircleStarService(NoorDbContext db) => _db = db;

    public async Task<CircleMonth?> GetCircleMonthAsync(int circleId, DateTime monthStart)
    {
        var circle = await _db.Circles.AsNoTracking()
            .Where(c => c.Id == circleId)
            .Select(c => new { c.Id, c.Name, c.IsExtra })
            .FirstOrDefaultAsync();
        if (circle == null) return null;

        var members = circle.IsExtra
            ? _db.Students.Where(s => s.ExtraEnrollments.Any(e => e.CircleId == circleId))
            : _db.Students.Where(s => s.CircleId == circleId);

        var students = await members.AsNoTracking()
            .Select(s => new { s.Id, s.User.FullName })
            .ToListAsync();
        var ids = students.Select(s => s.Id).ToList();

        var start = StarMonth.StartOf(monthStart);
        var end = StarMonth.EndOf(start);

        var points = await SumPointsAsync(ids, start, end);
        var ranks = CircleRanking.Rank(students.Select(s =>
        {
            var p = points.GetValueOrDefault(s.Id);
            return new PeriodPoints(s.Id, s.FullName, p.Hifz, p.Matn, p.Attendance);
        }));

        var award = await _db.CircleStarAwards.AsNoTracking()
            .FirstOrDefaultAsync(a => a.CircleId == circleId && a.MonthStart == start && !a.Student.IsDeleted); // تكريم الطالب المؤرشف يختفي معه

        return new CircleMonth(circle.Id, circle.Name, start, ranks, CircleRanking.Stars(ranks), award);
    }

    /// <summary>
    /// نقاط الفترة لمجموعة طلاب مفصّلة حسب المصدر — تستخدمها أيضاً لوحة المتصدرين.
    /// </summary>
    public async Task<Dictionary<int, (int Hifz, int Matn, int Attendance)>> SumPointsAsync(
        IReadOnlyCollection<int> studentIds, DateTime start, DateTime end)
    {
        var hifz = await ToDictionaryAsync(_db.HifzRecords
            .Where(r => studentIds.Contains(r.StudentId) && r.Date >= start && r.Date < end)
            .GroupBy(r => r.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(r => r.PointsAwarded))));
        var matn = await ToDictionaryAsync(_db.MatnRecords
            .Where(r => studentIds.Contains(r.StudentId) && r.Date >= start && r.Date < end)
            .GroupBy(r => r.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(r => r.PointsAwarded))));
        var attendance = await ToDictionaryAsync(_db.Attendances
            .Where(a => studentIds.Contains(a.StudentId) && a.Date >= start && a.Date < end)
            .GroupBy(a => a.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(a => a.PointsAwarded))));

        return studentIds.Distinct().ToDictionary(id => id, id => (
            hifz.GetValueOrDefault(id),
            matn.GetValueOrDefault(id),
            attendance.GetValueOrDefault(id)));
    }

    private sealed record StudentSum(int StudentId, int Sum);

    private static async Task<Dictionary<int, int>> ToDictionaryAsync(IQueryable<StudentSum> query) =>
        (await query.ToListAsync()).ToDictionary(r => r.StudentId, r => r.Sum);

    /// <summary>الحلقة التي يُحسب فيها ترتيب الطالب: حلقته الرسمية.</summary>
    public Task<int?> GetStudentCircleIdAsync(int studentId) =>
        _db.Students.AsNoTracking().Where(s => s.Id == studentId).Select(s => s.CircleId).FirstOrDefaultAsync();

    public Task<int> CountStarsAsync(int studentId) =>
        _db.CircleStarAwards.CountAsync(a => a.StudentId == studentId);
}
