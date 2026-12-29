using CampingRohani.Data;
using CampingRohani.Model;
using CampingRohani.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Pages.Admin.Payments
{
    /// <summary>
    /// One payment: proof viewer, participant / contact-person details to compare against,
    /// the registration's money summary, and Verify / Reject (UC-05).
    /// </summary>
    public class DetailModel : PageModel
    {
        private readonly CampingRohaniContext _context;
        private readonly IPaymentReviewService _reviews;
        private readonly IWebHostEnvironment _env;

        public DetailModel(CampingRohaniContext context, IPaymentReviewService reviews, IWebHostEnvironment env)
        {
            _context = context;
            _reviews = reviews;
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public string Id { get; set; } = "";

        [BindProperty]
        public string? RejectionReasonInput { get; set; }

        public Payment Payment { get; private set; } = null!;
        public Registration Registration { get; private set; } = null!;
        public List<Payment> OtherPayments { get; private set; } = new();
        public List<AdminAuditLog> History { get; private set; } = new();
        public string? ProofKind { get; private set; } // "image", "pdf" or null (missing)

        public decimal CampPrice { get; private set; }
        public decimal VerifiedPaid { get; private set; }
        public decimal PendingPaid { get; private set; }
        public decimal RemainingAfterThis { get; private set; }
        public string? NextPendingId { get; private set; }

        public string? ErrorMessage { get; private set; }

        [TempData]
        public string? FlashMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            return await LoadAsync() ? Page() : NotFound();
        }

        public async Task<IActionResult> OnPostVerifyAsync()
        {
            var result = await _reviews.VerifyAsync(Id, User, HttpContext.Connection.RemoteIpAddress?.ToString());
            return await AfterReviewAsync(result);
        }

        public async Task<IActionResult> OnPostRejectAsync()
        {
            var result = await _reviews.RejectAsync(Id, RejectionReasonInput ?? "", User, HttpContext.Connection.RemoteIpAddress?.ToString());
            return await AfterReviewAsync(result);
        }

        /// <summary>
        /// Streams the proof file from App_Data/Proofs (outside wwwroot), only to signed-in admins
        /// and only for payments inside their venue scope.
        /// </summary>
        public async Task<IActionResult> OnGetProofAsync()
        {
            var stored = await _reviews.ScopedPayments(User)
                .AsNoTracking()
                .Where(p => p.PaymentId == Id)
                .Select(p => p.DirectoryProofImage)
                .FirstOrDefaultAsync();

            var path = ResolveProofPath(stored);
            if (path is null)
            {
                return NotFound();
            }

            var contentType = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".pdf" => "application/pdf",
                _ => null
            };
            if (contentType is null)
            {
                return NotFound();
            }

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Cache-Control"] = "private, no-store";
            return PhysicalFile(path, contentType);
        }

        private async Task<IActionResult> AfterReviewAsync(ReviewResult result)
        {
            if (!result.Success)
            {
                if (!await LoadAsync())
                {
                    return NotFound();
                }
                ErrorMessage = result.Message;
                return Page();
            }

            FlashMessage = result.Message;

            // Go straight to the next payment waiting in the queue, if any.
            var next = await _reviews.ScopedPayments(User)
                .AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Pending && p.PaymentId != Id)
                .OrderBy(p => p.PaymentTime)
                .Select(p => p.PaymentId)
                .FirstOrDefaultAsync();

            return next is null
                ? RedirectToPage("/Admin/Payments/Index")
                : RedirectToPage("/Admin/Payments/Detail", new { id = next });
        }

        private async Task<bool> LoadAsync()
        {
            ViewData["Title"] = $"Pembayaran {Id}";

            try
            {
                var payment = await _reviews.ScopedPayments(User)
                .AsTracking()
                .Include(p => p.ContactPerson)
                .Include(p => p.Registration!).ThenInclude(r => r.Participant).ThenInclude(pa => pa.Region)
                .Include(p => p.Registration!).ThenInclude(r => r.Camp)
                .Include(p => p.Registration!).ThenInclude(r => r.Payments)
                .AsSplitQuery()
                .FirstOrDefaultAsync(p => p.PaymentId == Id);

                if (payment?.Registration is null)
                {
                    return false;
                }

                Payment = payment;
                Registration = payment.Registration;
                CampPrice = Registration.Camp?.Price ?? 0;

            }
            catch (Exception ex)
            {
                ErrorMessage = $"Gagal memuat data pembayaran: {ex.Message}";
                return false;
            }



            var campFee = Registration.Payments
                .Where(p => p.PaymentType is PaymentType.DP or PaymentType.Full)
                .ToList();
            VerifiedPaid = campFee.Where(p => p.Status is PaymentStatus.Verified or PaymentStatus.Success).Sum(p => p.Amount);
            PendingPaid = campFee.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);
            RemainingAfterThis = Math.Max(0, CampPrice - VerifiedPaid
                - (Payment.Status == PaymentStatus.Pending && Payment.PaymentType is PaymentType.DP or PaymentType.Full ? Payment.Amount : 0));

            OtherPayments = Registration.Payments
                .Where(p => p.PaymentId != Payment.PaymentId && p.PaymentType != PaymentType.NotPaid)
                .OrderByDescending(p => p.PaymentTime)
                .ToList();

            History = await _context.AdminAuditLogs
                .AsNoTracking()
                .Where(a => a.EntityType == nameof(Model.Payment) && a.EntityId == Payment.PaymentId)
                .OrderByDescending(a => a.CreatedTime)
                .ToListAsync();

            var proofPath = ResolveProofPath(Payment.DirectoryProofImage);
            ProofKind = proofPath is null
                ? null
                : Path.GetExtension(proofPath).Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? "pdf" : "image";

            if (Payment.Status == PaymentStatus.Pending)
            {
                NextPendingId = await _reviews.ScopedPayments(User)
                    .AsNoTracking()
                    .Where(p => p.Status == PaymentStatus.Pending && p.PaymentId != Id)
                    .OrderBy(p => p.PaymentTime)
                    .Select(p => p.PaymentId)
                    .FirstOrDefaultAsync();
            }

            return true;
        }

        // Stored value looks like "App_Data\Proofs\<guid>.jpg". Only the file name is trusted,
        // and the file must live directly inside App_Data/Proofs.
        private string? ResolveProofPath(string? stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
            {
                return null;
            }

            var fileName = Path.GetFileName(stored.Replace('\\', '/'));
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            var full = Path.Combine(_env.ContentRootPath, "App_Data", "Proofs", fileName);
            return System.IO.File.Exists(full) ? full : null;
        }
    }
}
