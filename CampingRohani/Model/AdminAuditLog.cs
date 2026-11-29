using System.ComponentModel.DataAnnotations;

namespace CampingRohani.Model
{
    /// <summary>
    /// Append-only record of staff actions that touch money or access (FR-18):
    /// payment verify / reject now; refunds, open/close registration, account changes later.
    /// Never updated or deleted by the app.
    /// </summary>
    public class AdminAuditLog
    {
        [Key]
        public long AdminAuditLogId { get; set; }

        [MaxLength(450)]
        public string UserId { get; set; } = "";

        // Snapshot of the name at the time, so the log still reads well if the account changes.
        [MaxLength(200)]
        public string UserName { get; set; } = "";

        // See AuditActions, e.g. "PaymentVerified", "PaymentRejected".
        [MaxLength(50)]
        public string Action { get; set; } = "";

        [MaxLength(50)]
        public string EntityType { get; set; } = "";

        [MaxLength(100)]
        public string EntityId { get; set; } = "";

        public decimal? Amount { get; set; }

        [MaxLength(1000)]
        public string? Details { get; set; }

        [MaxLength(64)]
        public string? IpAddress { get; set; }

        public DateTime CreatedTime { get; set; } = DateTime.Now;
    }

    public static class AuditActions
    {
        public const string PaymentVerified = "PaymentVerified";
        public const string PaymentRejected = "PaymentRejected";
        public const string Login = "Login";
    }
}
