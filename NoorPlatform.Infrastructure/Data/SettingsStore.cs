using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;

namespace NoorPlatform.Infrastructure.Data;

/// <summary>
/// قراءة وكتابة إعدادات المركز من جدول المفتاح/القيمة <see cref="Setting"/>.
/// كل خاصية في <see cref="PlatformSettings"/> صف باسمها؛ الخاصية الغائبة تأخذ قيمتها الافتراضية.
/// </summary>
public static class SettingsStore
{
    public const string MatnsKey = "Matns";

    private static readonly PropertyInfo[] Properties = typeof(PlatformSettings)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.CanRead && p.CanWrite && p.Name != nameof(PlatformSettings.UpdatedAt))
        .ToArray();

    /// <summary>أسماء مفاتيح الإعدادات (بدون قائمة المتون).</summary>
    public static IReadOnlyList<string> Keys { get; } = Properties.Select(p => p.Name).ToArray();

    /// <summary>
    /// إعدادات المركز، أو null إن لم تُحفظ أي إعدادات بعد (كما كان سلوك الجدول القديم الفارغ).
    /// </summary>
    public static async Task<PlatformSettings?> LoadSettingsAsync(this NoorDbContext db, CancellationToken ct = default)
    {
        var rows = await db.Settings.AsNoTracking()
            .Where(s => s.Key != MatnsKey)
            .ToListAsync(ct);
        return rows.Count == 0 ? null : FromRows(rows);
    }

    public static PlatformSettings FromRows(IEnumerable<Setting> rows)
    {
        var settings = new PlatformSettings();
        var latest = DateTime.MinValue;
        var byKey = new Dictionary<string, Setting>(StringComparer.Ordinal);
        foreach (var r in rows) byKey[r.Key] = r;

        foreach (var p in Properties)
        {
            if (!byKey.TryGetValue(p.Name, out var row)) continue;
            if (row.UpdatedAt > latest) latest = row.UpdatedAt;
            if (TryParse(row.Value, p.PropertyType, out var value))
                p.SetValue(settings, value);
        }
        if (latest > DateTime.MinValue) settings.UpdatedAt = latest;
        return settings;
    }

    /// <summary>يجهّز حفظ كل الإعدادات (إضافة أو تعديل الصفوف). الحفظ الفعلي بـ SaveChangesAsync من المُستدعي.</summary>
    public static async Task StageSettingsAsync(this NoorDbContext db, PlatformSettings settings, CancellationToken ct = default)
    {
        var existing = await db.Settings
            .Where(s => s.Key != MatnsKey)
            .ToDictionaryAsync(s => s.Key, StringComparer.Ordinal, ct);
        var now = DateTime.UtcNow;

        foreach (var p in Properties)
        {
            var text = Format(p.GetValue(settings));
            if (existing.TryGetValue(p.Name, out var row))
            {
                if (row.Value == text) continue;
                row.Value = text;
                row.UpdatedAt = now;
            }
            else
            {
                db.Settings.Add(new Setting { Key = p.Name, Value = text, UpdatedAt = now });
            }
        }
    }

    // ─── قائمة المتون ───

    public static async Task<List<Matn>> LoadMatnsAsync(this NoorDbContext db, CancellationToken ct = default)
    {
        var json = await db.Settings.AsNoTracking()
            .Where(s => s.Key == MatnsKey)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(json)) return new List<Matn>();
        try { return JsonSerializer.Deserialize<List<Matn>>(json) ?? new List<Matn>(); }
        catch (JsonException) { return new List<Matn>(); }
    }

    public static async Task StageMatnsAsync(this NoorDbContext db, List<Matn> matns, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(matns);
        var row = await db.Settings.FirstOrDefaultAsync(s => s.Key == MatnsKey, ct);
        if (row == null)
            db.Settings.Add(new Setting { Key = MatnsKey, Value = json, UpdatedAt = DateTime.UtcNow });
        else
        {
            row.Value = json;
            row.UpdatedAt = DateTime.UtcNow;
        }
    }

    // ─── تحويل القيم (صيغة ثابتة InvariantCulture) ───

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        bool b => b ? "true" : "false",
        DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static bool TryParse(string text, Type type, out object? value)
    {
        var inv = CultureInfo.InvariantCulture;
        value = null;
        if (type == typeof(string)) { value = text; return true; }
        if (type == typeof(bool))
        {
            if (text == "1") { value = true; return true; }
            if (text == "0") { value = false; return true; }
            if (bool.TryParse(text, out var b)) { value = b; return true; }
            return false;
        }
        if (type == typeof(int) && int.TryParse(text, NumberStyles.Integer, inv, out var i)) { value = i; return true; }
        if (type == typeof(double) && double.TryParse(text, NumberStyles.Float, inv, out var d)) { value = d; return true; }
        if (type == typeof(decimal) && decimal.TryParse(text, NumberStyles.Number, inv, out var m)) { value = m; return true; }
        if (type == typeof(DateTime) && DateTime.TryParse(text, inv, DateTimeStyles.RoundtripKind, out var dt)) { value = dt; return true; }
        return false;
    }
}
