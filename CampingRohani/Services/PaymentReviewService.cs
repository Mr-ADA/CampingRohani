using System.Globalization;
using System.Security.Claims;
using CampingRohani.Data;
using CampingRohani.Model;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Services
{
    /// <summary>
    /// UC-05 payment verification. A payment can only be reviewed while it is Pending, and the
    /// status change is a conditional UPDATE, so two admins clicking at once cannot both win.
    /// Every decision is written to AdminAuditLogs with who, when and the amount (FR-18).
    /// Verified payments count as received in "Cek Pendaftaran" and the payment page;
    /// rejected ones stop counting and the participant can resubmit (UC-04).
    /// </summary>
    public class PaymentReviewService : IPaymentReviewService
    {
        public const int MaxReasonLength = 500;
        private static readonly CultureInfo IdCulture = new("id-ID");

        private readonly CampingRohaniContext _context;
        private readonly ILogger<PaymentReviewService> _logger;

        public PaymentReviewService(CampingRohaniContext context, ILogger<PaymentReviewService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IQueryable<Payment> ScopedPayments(ClaimsPrincipal staff)
        {
            var venueId = staff.GetVenueScope();
            var query = _context.Payments.Where(p => p.PaymentType != PaymentType.NotPaid);
            if (venueId is not null)
            {
                query = query.Where(p => p.Registration!.Camp!.VenueId == venueId);
            }
            return query;
        }

        public Task<ReviewResult> VerifyAsync(string paymentId, ClaimsPrincipal staff, string? ipAddress)
            => ReviewAsync(paymentId, PaymentStatus.Verified, null, staff, ipAddress);

        public Task<ReviewResult> RejectAsync(string paymentId, string reason, ClaimsPrincipal staff, string? ipAddress)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length == 0)
            {
                return Task.FromResult(ReviewResult.Fail("Alasan penolakan wajib diisi, supaya peserta tahu apa yang harus diperbaiki."));
            }
            if (reason.Length > MaxReasonLength)
            {
                return Task.FromResult(ReviewResult.Fail($"Alasan penolakan maksimal {MaxReasonLength} karakter."));
            }
            return ReviewAsync(paymentId, PaymentStatus.Rejected, reason, staff, ipAddress);
        }

        private async Task<ReviewResult> ReviewAsync(
            string paymentId, PaymentStatus newStatus, string? reason, ClaimsPrincipal staff, string? ipAddress)
        {
            var userId = staff.GetUserId();
            var userName = staff.GetFullName();
            if (string.IsNullOrEmpty(userId))
            {
                return ReviewResult.Fail("Sesi login tidak valid. Silakan login ulang.");
            }

            // Venue scope check: a venue admin can't review another venue's payment by guessing its id.
            var payment = await ScopedPayments(staff)
                .AsNoTracking()
                .Where(p => p.PaymentId == paymentId)
                .Select(p => new { p.PaymentId, p.Status, p.Amount, p.PaymentType, p.RegistrationId })
                .FirstOrDefaultAsync();

            if (payment is null)
            {
                return ReviewResult.Fail("Pembayaran tidak ditemukan.");
            }
            if (payment.Status != PaymentStatus.Pending)
            {
                return ReviewResult.Fail("Pembayaran ini sudah diproses sebelumnya. Muat ulang halaman untuk melihat status terbaru.");
            }

            var now = DateTime.Now;
            await using var tx = await _context.Database.BeginTransactionAsync();

            // Conditional update: only succeeds if the payment is still Pending right now.
            var rows = await _context.Payments
                .Where(p => p.PaymentId == paymentId && p.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, newStatus)
                    .SetProperty(p => p.RejectionReason, (string?)reason)
                    .SetProperty(p => p.ReviewedByUserId, userId)
                    .SetProperty(p => p.ReviewedByName, userName)
                    .SetProperty(p => p.ReviewedTime, (DateTime?)now)
                    .SetProperty(p => p.UpdatedTime, now));

            if (rows == 0)
            {
                await tx.RollbackAsync();
                return ReviewResult.Fail("Pembayaran ini baru saja diproses oleh admin lain. Muat ulang halaman.");
            }

            var verified = newStatus == PaymentStatus.Verified;
            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                UserId = userId,
                UserName = userName,
                Action = verified ? AuditActions.PaymentVerified : AuditActions.PaymentRejected,
                EntityType = nameof(Payment),
                EntityId = paymentId,
                Amount = payment.Amount,
                Details = verified
                    ? $"{payment.PaymentType} untuk {payment.RegistrationId}"
                    : $"{payment.PaymentType} untuk {payment.RegistrationId}. Alasan: {reason}",
                IpAddress = ipAddress,
                CreatedTime = now
            });
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation("Payment {PaymentId} {Status} by {UserId}", paymentId, newStatus, userId);

            var amountText = "Rp" + payment.Amount.ToString("N0", IdCulture);
            return verified
                ? ReviewResult.Ok($"Pembayaran {paymentId} ({amountText}) diverifikasi.")
                : ReviewResult.Ok($"Pembayaran {paymentId} ({amountText}) ditolak. Peserta bisa mengunggah ulang bukti.");
        }
    }
}
