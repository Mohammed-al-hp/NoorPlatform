namespace NoorPlatform.Core.Entities;

/// <summary>متن من قائمة المتون المعتمدة في المركز. ليس جدولاً: القائمة محفوظة في الإعدادات (المفتاح Matns).</summary>
public class Matn
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
