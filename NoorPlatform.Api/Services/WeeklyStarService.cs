using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;
using NoorPlatform.Core.Services;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Services;

public sealed record CircleWeek(
    int CircleId,
    string CircleName,
    DateTime WeekStart,
    IReadOnlyList<WeeklyRank> Ranks,
    IReadOnlyList<WeeklyRank> Stars,
    WeeklyStarAward? Award);

/// <summary>
/// يحسب نقاط الأسبوع لطلاب الحلقة من النقاط المحفوظة في السجلات نفسها
/// (الحضور والتسميع والمتن)، فلا يحتاج جدولاً أو حقلاً إضافياً للنقاط الأسبوعية.
/// </summary>
public class WeeklyStarService
{
    private readonly NoorDbContext _db;

    public WeeklyStarService(NoorDbContext db) => _db = db;

    public async Task<CircleWeek?> GetCircleWeekAsync(int circleId, DateTime weekStart)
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

        var start = weekStart.Date;
        var end = StudyWeek.EndOf(start);

        var hifz = await ToDictionaryAsync(_db.HifzRecords
            .Where(r => ids.Contains(r.StudentId) && r.Date >= start && r.Date < end)
            .GroupBy(r => r.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(r => r.PointsAwarded))));
        var matn = await ToDictionaryAsync(_db.MatnRecords
            .Where(r => ids.Contains(r.StudentId) && r.Date >= start && r.Date < end)
            .GroupBy(r => r.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(r => r.PointsAwarded))));
        var attendance = await ToDictionaryAsync(_db.Attendances
            .Where(a => ids.Contains(a.StudentId) && a.Date >= start && a.Date < end)
            .GroupBy(a => a.StudentId)
            .Select(g => new StudentSum(g.Key, g.Sum(a => a.PointsAwarded))));

        var ranks = WeeklyRanking.Rank(students.Select(s => new WeeklyPoints(
            s.Id, s.FullName,
            hifz.GetValueOrDefault(s.Id),
            matn.GetValueOrDefault(s.Id),
            attendance.GetValueOrDefault(s.Id))));

        var award = await _db.WeeklyStarAwards.AsNoTracking()
            .FirstOrDefaultAsync(a => a.CircleId == circleId && a.WeekStart == start);

        return new CircleWeek(circle.Id, circle.Name, start, ranks, WeeklyRanking.Stars(ranks), award);
    }

    private sealed record StudentSum(int StudentId, int Sum);

    private static async Task<Dictionary<int, int>> ToDictionaryAsync(IQueryable<StudentSum> query) =>
        (await query.ToListAsync()).ToDictionary(r => r.StudentId, r => r.Sum);

    /// <summary>الحلقة التي يُحسب فيها ترتيب الطالب: حلقته الرسمية.</summary>
    public Task<int?> GetStudentCircleIdAsync(int studentId) =>
        _db.Students.AsNoTracking().Where(s => s.Id == studentId).Select(s => s.CircleId).FirstOrDefaultAsync();

    public Task<int> CountStarsAsync(int studentId) =>
        _db.WeeklyStarAwards.CountAsync(a => a.StudentId == studentId);
}
