using System;

namespace NoorPlatform.Core.Entities;

/// <remarks>صف في جدول المعاملات المالية (انظر <see cref="FinancialTransaction"/>).</remarks>
public class Payment : FinancialTransaction
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int ParentId { get; set; }
    public Parent Parent { get; set; } = null!;

    public DateTime DueDate { get; set; }
    public DateTime? PaidDate { get; set; }
    
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
}
