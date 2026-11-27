using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Controllers;

/// <summary>قائمة المتون المعتمدة. محفوظة في الإعدادات (المفتاح Matns) لا في جدول مستقل.</summary>
[ApiController]
[Route("api/matns")]
[Authorize]
public class MatnsController : ControllerBase
{
    private readonly NoorDbContext _context;

    public MatnsController(NoorDbContext context)
    {
        _context = context;
    }

    // GET /api/matns — المتون النشطة فقط (للاستخدام بنماذج التسجيل)
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
    {
        var matns = (await _context.LoadMatnsAsync())
            .Where(m => includeInactive || m.IsActive)
            .OrderBy(m => m.Name)
            .Select(m => new { m.Id, m.Name, m.IsActive })
            .ToList();

        return Ok(matns);
    }

    // POST /api/matns
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateMatnDefinitionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "اسم المتن مطلوب" });

        var name = request.Name.Trim();
        var list = await _context.LoadMatnsAsync();
        if (list.Any(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)))
            return BadRequest(new { message = "هذا المتن مُضاف مسبقًا" });

        var matn = new Matn { Id = list.Count == 0 ? 1 : list.Max(m => m.Id) + 1, Name = name };
        list.Add(matn);
        await _context.StageMatnsAsync(list);
        await _context.SaveChangesAsync();

        return Ok(new { message = "تم إضافة المتن", matn.Id, matn.Name });
    }

    // PUT /api/matns/{id}/toggle — تفعيل/تعطيل بدل الحذف (حفاظًا على السجلات التاريخية المرتبطة بالاسم)
    [HttpPut("{id}/toggle")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Toggle(int id)
    {
        var list = await _context.LoadMatnsAsync();
        var matn = list.FirstOrDefault(m => m.Id == id);
        if (matn == null)
            return NotFound(new { message = "المتن غير موجود" });

        matn.IsActive = !matn.IsActive;
        await _context.StageMatnsAsync(list);
        await _context.SaveChangesAsync();

        return Ok(new { message = matn.IsActive ? "تم تفعيل المتن" : "تم تعطيل المتن", matn.IsActive });
    }
}

public class CreateMatnDefinitionRequest
{
    public string Name { get; set; } = string.Empty;
}
