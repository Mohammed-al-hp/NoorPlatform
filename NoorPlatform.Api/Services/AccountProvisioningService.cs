using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;

namespace NoorPlatform.Api.Services;

public class AccountProvisioningService
{
    public static string GenerateSecurePassword(int length = 12)
    {
        const string lower = "abcdefghijklmnopqrstuvwxyz";
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string digits = "1234567890";
        const string specials = "!@#$%^&*";
        const string allChars = lower + upper + digits + specials;

        var res = new char[length];
        res[0] = lower[System.Security.Cryptography.RandomNumberGenerator.GetInt32(lower.Length)];
        res[1] = upper[System.Security.Cryptography.RandomNumberGenerator.GetInt32(upper.Length)];
        res[2] = digits[System.Security.Cryptography.RandomNumberGenerator.GetInt32(digits.Length)];
        res[3] = specials[System.Security.Cryptography.RandomNumberGenerator.GetInt32(specials.Length)];

        for (int i = 4; i < length; i++)
        {
            res[i] = allChars[System.Security.Cryptography.RandomNumberGenerator.GetInt32(allChars.Length)];
        }

        for (int i = res.Length - 1; i > 0; i--)
        {
            int j = System.Security.Cryptography.RandomNumberGenerator.GetInt32(i + 1);
            var temp = res[i];
            res[i] = res[j];
            res[j] = temp;
        }

        return new string(res);
    }

    private readonly UserManager<User> _userManager;
    private readonly NoorDbContext _context;

    public AccountProvisioningService(UserManager<User> userManager, NoorDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public static string NormalizePhone(string phone) => LibyanPhone.Normalize(phone);

    public static string ToDisplayPhone(string normalized) => LibyanPhone.ToDisplay(normalized);

    public async Task<string> GenerateStudentUsernameAsync()
    {
        while (true)
        {
            var name = "st" + System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 999999);
            if (await _userManager.FindByNameAsync(name) == null) return name;
        }
    }
    public async Task<(User User, string TempPassword, string? Error)> CreateUserAsync(
        string phone,
        string fullName,
        UserRole role,
        string? usernameOverride = null)
    {
        var normalized = usernameOverride ?? NormalizePhone(phone);
        if (usernameOverride == null && !LibyanPhone.IsValid(phone))
            return (null!, string.Empty, "رقم الهاتف غير صالح. يجب أن يبدأ بـ 09 ويتكون من 10 أرقام");

        if (await _userManager.FindByNameAsync(normalized) != null)
            return (null!, string.Empty, "رقم الهاتف مستخدم بالفعل");

        var user = new User
        {
            UserName = normalized,
            // لا بريد إلكتروني: الدخول برقم الهاتف الليبي، أو باسم المستخدم للطالب الذي لا يملك هاتفاً
            PhoneNumber = usernameOverride == null ? normalized : null,
            FullName = fullName.Trim(),
            Role = role,
            MustChangePassword = true,
            IsActive = true
        };

        var tempPassword = GenerateSecurePassword();
        var result = await _userManager.CreateAsync(user, tempPassword);
        if (!result.Succeeded)
            return (null!, string.Empty, string.Join("، ", result.Errors.Select(e => e.Description)));

        // الدور محفوظ في User.Role ويُقرأ منه في التوكن، فلا يحتاج جدول أدوار منفصلاً

        return (user, tempPassword, null);
    }

    /// <summary>
    /// البحث عن ولي أمر بالرقم أو إنشاء حساب جديد.
    /// تنبيه: لا يتم استدعاء SaveChangesAsync هنا - المُستدعي مسؤول عن الحفظ لتجنب Partial Commits.
    /// </summary>
    public async Task<(User? Parent, string? TempPassword, string? Error)> EnsureParentAsync(string parentName, string parentPhone)
    {
        var normalized = NormalizePhone(parentPhone);
        if (string.IsNullOrEmpty(normalized))
            return (null, null, null);

        // يشمل أولياء الأمور المؤرشفين: ولي الأمر العائد يُعاد تفعيله بدل إنشاء حساب مكرر
        var existing = await _context.Users
            .Where(u => u.Role == UserRole.Parent)
            .OrderBy(u => u.IsArchived)
            .FirstOrDefaultAsync(u => u.PhoneNumber == normalized || u.UserName == normalized);

        if (existing != null)
        {
            if (existing.IsArchived || !existing.IsActive)
            {
                existing.IsArchived = false;
                existing.IsActive = true;
                _context.AuditLogs.Add(new AuditLog
                {
                    UserId = "System",
                    Action = AuditAction.Update,
                    EntityName = "Parent",
                    EntityId = existing.Id.ToString(),
                    NewValues = "{\"Event\":\"ArchivedParentRestoredOnReRegistration\"}"
                });
            }
            return (existing, null, null);
        }

        // الرقم مستخدم لحساب آخر ليس ولي أمر (مثلاً محفظ أو طالب)
        var otherUser = await _userManager.FindByNameAsync(normalized);
        if (otherUser != null)
            return (null, null, $"رقم ولي الأمر مستخدم لحساب آخر ({otherUser.FullName}). استخدم رقماً مختلفاً.");

        var (parentUser, tempPassword, err) = await CreateUserAsync(
            normalized,
            string.IsNullOrWhiteSpace(parentName) ? "ولي أمر" : parentName.Trim(),
            UserRole.Parent);

        if (err != null)
            return (null, null, err);

        // ولي الأمر هو حسابه نفسه (دور Parent)؛ لا صف إضافي في جدول آخر
        return (parentUser, tempPassword, null);
    }
}

public record AccountCredentialsDto(
    string FullName,
    string Phone,
    string DisplayPhone,
    string TempPassword,
    string Role,
    bool MustChangePassword);
