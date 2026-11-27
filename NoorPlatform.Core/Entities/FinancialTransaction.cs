namespace NoorPlatform.Core.Entities;

/// <summary>
/// أساس المعاملات المالية للمركز. الرسوم المستحقة على أولياء الأمور (<see cref="Payment"/>، إيراد)
/// والمصروفات (<see cref="Expense"/>) محفوظة في جدول واحد هو FinancialTransactions،
/// ويميّز بينها العمود Direction (وراثة «جدول واحد للتسلسل» TPH). المبلغ والوصف والتاريخ أعمدة مشتركة.
/// </summary>
public abstract class FinancialTransaction
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
}
