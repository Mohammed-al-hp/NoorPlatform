using System;

namespace NoorPlatform.Core.Entities
{
    public enum AuditAction
    {
        Create,
        Update,
        Delete,
        /// <summary>نشاط معروض في لوحة التحكم (بديل جدول ActivityFeeds).</summary>
        Activity
    }

    /// <summary>
    /// سجل التدقيق: كل إضافة أو تعديل أو حذف (يُملأ تلقائياً عبر AuditInterceptor)، ونشاطات لوحة التحكم.
    /// صف في جدول التواصل والسجلات (EntryType = Audit)؛ الإجراء في عمود Kind والوقت في CreatedAt.
    /// </summary>
    public class AuditLog : CommunicationRecord
    {
        /// <summary>من قام بالعملية: رقم المستخدم، أو «System» للعمليات الآلية.</summary>
        public string UserId { get; set; } = string.Empty;

        public AuditAction Action { get; set; }

        /// <summary>الجدول المعدَّل، أو نوع النشاط (حضور، تسميع، شهادة...).</summary>
        public string EntityName { get; set; } = string.Empty;

        public string EntityId { get; set; } = string.Empty;

        public string? OldValues { get; set; } // JSON
        public string? NewValues { get; set; } // JSON

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
