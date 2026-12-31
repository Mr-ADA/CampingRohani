using System.Globalization;
using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Model;
using CampingRohani.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Pages
{
    // Allow a little headroom over the 5 MB proof limit for the other form fields.
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public class PaymentPageModel : PageModel
    {
        // TODO(OQ-1): replace with the committee's official DP amount once decided.
        public const decimal MinDpAmount = 50_000m;
        public const long MaxProofBytes = 5 * 1024 * 1024;
        private const string SuccessTempDataKey = "PaymentSuccess";
        private static readonly CultureInfo IdCulture = new("id-ID");

        private readonly ILogger<PaymentPageModel> _logger;
        private readonly CampingRohaniContext _context;
        private readonly ICounterService _counterService;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _configuration;
        private readonly IRegistrationAccess _access;

        public PaymentPageModel(
            ILogger<PaymentPageModel> logger,
            CampingRohaniContext context,
            ICounterService counterService,
            IWebHostEnvironment env,
            IConfiguration configuration,
            IRegistrationAccess access)
        {
            _logger = logger;
            _context = context;
            _counterService = counterService;
            _env = env;
            _configuration = configuration;
            _access = access;
        }

        [BindProperty(SupportsGet = true)]
        public string RegistrationId { get; set; } = "";

        [BindProperty]
        public string SelectedPaymentType { get; set; } = "";

        [BindProperty]
        public decimal Amount { get; set; }

        [BindProperty]
        public int ContactPersonId { get; set; }

        [BindProperty]
        public string Notes { get; set; } = "";

        [BindProperty]
        public IFormFile? ProofImage { get; set; }

        // Display state
        public Registration? Registration { get; private set; }
        public Participant? Participant { get; private set; }
        public Camp? Camp { get; private set; }
        public Payment? CurrentPayment { get; private set; }
        public decimal CampPrice { get; private set; }
        public string ParticipantName { get; private set; } = "-";
        public string CampName { get; private set; } = "-";
        public string StatusText { get; private set; } = "Belum Dibayar";
        public string StatusClass { get; private set; } = "notpaid";
        public List<IGrouping<Region, ContactPerson>> RegionsWithContacts { get; private set; } = new();
        public List<ContactPerson> ContactPersonsInRegion { get; private set; } = new();
        public string RegionName { get; private set; } = "-";
        public string CampDatesText { get; private set; } = "";
        public string CampCity { get; private set; } = "";
        public int SelectedContactId { get; private set; }
        public ContactPerson? SelectedContact { get; private set; }

        public decimal PaidAmount { get; private set; }
        public decimal RemainingAmount { get; private set; }
        public bool CanSubmitPayment { get; private set; }
        public string? BlockedReason { get; private set; }

        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        // Success dialog shown once, right after a DP / full payment is submitted.
        public bool ShowSuccessDialog { get; private set; }
        public string? WhatsAppGroupUrl { get; private set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!_access.IsGranted(RegistrationId)) return RedirectToCheck();

            ViewData["ThinFooter"] = true;
            SuccessMessage = TempData[SuccessTempDataKey] as string;
            ShowSuccessDialog = SuccessMessage is not null;
            if (ShowSuccessDialog)
            {
                WhatsAppGroupUrl = GetWhatsAppGroupUrl();
            }

            try
            {
                await LoadAsync();
            }
            catch (Exception ex)
            {
                ClsHelper.LogError(ex, "Error loading payment page");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!_access.IsGranted(RegistrationId)) return RedirectToCheck();

            ViewData["ThinFooter"] = true;
            string? savedProofPath = null;

            try
            {
                await LoadAsync();

                if (Registration is null || Camp is null)
                {
                    return NotFound();
                }

                // Only one payment may wait for verification at a time, and a fully
                // paid registration accepts no further camp payments.
                if (!CanSubmitPayment)
                {
                    ErrorMessage = BlockedReason;
                    return Page();
                }

                var isFull = string.Equals(SelectedPaymentType, nameof(Model.PaymentType.Full), StringComparison.OrdinalIgnoreCase);
                var isDp = string.Equals(SelectedPaymentType, nameof(Model.PaymentType.DP), StringComparison.OrdinalIgnoreCase);

                if (!isFull && !isDp)
                {
                    ErrorMessage = "Jenis pembayaran tidak valid.";
                    return Page();
                }

                // Full = whatever is still owed (server-side, never trusted from the form).
                // DP = user-entered amount, bounded so it cannot be trivial or exceed the balance.
                var finalAmount = isFull ? RemainingAmount : Amount;
                if (isDp)
                {
                    if (Amount < MinDpAmount)
                    {
                        ErrorMessage = $"Jumlah DP minimal Rp{MinDpAmount.ToString("N0", IdCulture)}.";
                        return Page();
                    }
                    if (Amount >= RemainingAmount)
                    {
                        ErrorMessage = "Jumlah DP harus lebih kecil dari sisa pembayaran. Pilih pembayaran penuh untuk melunasi.";
                        return Page();
                    }
                }
                if (finalAmount <= 0)
                {
                    ErrorMessage = "Jumlah transfer tidak valid.";
                    return Page();
                }

                var contactPerson = await _context.ContactPersons
                    .FirstOrDefaultAsync(cp => cp.ContactPersonId == ContactPersonId
                        && cp.RegionId == Registration.Participant.RegionId);
                if (contactPerson is null)
                {
                    ErrorMessage = "Contact person tidak valid.";
                    return Page();
                }

                var proof = await ValidateProofAsync(ProofImage);
                if (proof.Error is not null)
                {
                    ErrorMessage = proof.Error;
                    return Page();
                }

                savedProofPath = await SaveProofAsync(proof.Content!, proof.Extension!);
                var paymentType = isFull ? Model.PaymentType.Full : Model.PaymentType.DP;
                var note = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
                string? replacedProofPath = null;

                // Reuse an existing record when there is one to fill:
                //  - the "NotPaid" placeholder created at registration, or
                //  - the latest payment if it was rejected (resubmission replaces it, UC-04).
                var reusable = Registration.Payments
                    .FirstOrDefault(p => p.PaymentType == Model.PaymentType.NotPaid)
                    ?? (CurrentPayment?.Status == PaymentStatus.Rejected ? CurrentPayment : null);

                if (reusable is not null)
                {
                    replacedProofPath = reusable.DirectoryProofImage;
                    reusable.PaymentType = paymentType;
                    reusable.Amount = finalAmount;
                    reusable.ContactPersonId = contactPerson.ContactPersonId;
                    reusable.Notes = note;
                    reusable.RejectionReason = null;
                    reusable.DirectoryProofImage = savedProofPath;
                    reusable.Status = PaymentStatus.Pending;
                    reusable.PaymentTime = DateTime.Now;
                    reusable.UpdatedTime = DateTime.Now;
                    await _context.SaveChangesAsync();
                }
                else
                {
                    await using var tx = await _context.Database.BeginTransactionAsync();

                    var running = await _counterService.NextPaymentAsync(Registration.CampId);

                    var payment = new Payment
                    {
                        PaymentId = running.PaymentId,
                        IdNum = running.RunningNumber,
                        RegistrationId = Registration.RegistrationId,
                        ContactPersonId = contactPerson.ContactPersonId,
                        Amount = finalAmount,
                        PaymentType = paymentType,
                        Status = PaymentStatus.Pending,
                        DirectoryProofImage = savedProofPath,
                        Notes = note,
                        PaymentTime = DateTime.Now,
                        CreatedTime = DateTime.Now,
                        UpdatedTime = DateTime.Now
                    };

                    _context.Payments.Add(payment);
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                }

                // The rejected proof is no longer referenced by any record.
                DeleteProofQuietly(replacedProofPath);

                // Post/Redirect/Get: a browser refresh must not resubmit the payment.
                TempData[SuccessTempDataKey] = "Pembayaran berhasil dikirim. Menunggu verifikasi panitia.";
                return RedirectToPage(new { RegistrationId });
            }
            catch (Exception ex)
            {
                // Don't leave an orphan file behind when the database save failed.
                DeleteProofQuietly(savedProofPath);
                ClsHelper.LogError(ex, "Error processing payment");
                ErrorMessage = "Terjadi kesalahan saat memproses pembayaran. Silakan coba lagi.";
                return Page();
            }
        }

        // Same answer whether or not the code exists, so this can't be used to find valid codes.
        private IActionResult RedirectToCheck()
        {
            TempData[IndexModel.CheckNoticeKey] = "Masukkan nomor HP dan nomor registrasi untuk membuka halaman pembayaran.";
            return RedirectToPage("/Index", null, null, "cek");
        }

        private async Task LoadAsync()
        {
            Registration = await _context.Registrations
                .Include(r => r.Participant)
                .Include(r => r.Camp)
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.RegistrationId == RegistrationId);

            if (Registration is null)
            {
                return;
            }

            Participant = Registration.Participant;
            Camp = Registration.Camp;

            // Ignore the "NotPaid" placeholder when describing the current payment.
            CurrentPayment = Registration.Payments
                .Where(p => p.PaymentType != PaymentType.NotPaid)
                .OrderByDescending(p => p.PaymentTime)
                .FirstOrDefault();

            CampPrice = Camp?.Price ?? 0;
            ParticipantName = Participant?.Name ?? "-";
            CampName = Camp?.CampName ?? "-";

            if (Camp is not null)
            {
                var sameMonth = Camp.StartDate.Month == Camp.EndDate.Month && Camp.StartDate.Year == Camp.EndDate.Year;
                var startText = Camp.StartDate.ToString(sameMonth ? "dd" : "dd MMM", IdCulture);
                var endText = Camp.EndDate.ToString("dd MMMM yyyy", IdCulture);
                CampDatesText = $"{startText}–{endText}";
                CampCity = Camp.CampLocation
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .LastOrDefault()?.Trim() ?? "";
            }

            if (CurrentPayment is null)
            {
                StatusText = "Menunggu pembayaran";
                StatusClass = "notpaid";
            }
            else
            {
                StatusText = CurrentPayment.Status switch
                {
                    PaymentStatus.Success or PaymentStatus.Verified => "Pembayaran Diterima",
                    PaymentStatus.Rejected => "Pembayaran Ditolak",
                    _ => "Menunggu Verifikasi"
                };
                StatusClass = CurrentPayment.Status switch
                {
                    PaymentStatus.Success or PaymentStatus.Verified => "success",
                    PaymentStatus.Rejected => "rejected",
                    _ => "pending"
                };
            }

            // Money counts toward the balance unless it was rejected.
            PaidAmount = Registration.Payments
                .Where(p => p.PaymentType is PaymentType.DP or PaymentType.Full
                    && p.Status != PaymentStatus.Rejected)
                .Sum(p => p.Amount);
            RemainingAmount = Math.Max(0, CampPrice - PaidAmount);

            if (CurrentPayment?.Status == PaymentStatus.Pending)
            {
                CanSubmitPayment = false;
                BlockedReason = "Pembayaran sebelumnya masih menunggu verifikasi panitia. Kamu bisa mengirim pembayaran berikutnya setelah diverifikasi.";
            }
            else if (RemainingAmount <= 0)
            {
                CanSubmitPayment = false;
                BlockedReason = "Biaya camping sudah lunas. Terima kasih!";
            }
            else
            {
                CanSubmitPayment = true;
            }

            RegionsWithContacts = await _context.ContactPersons
                .AsNoTracking()
                .Include(cp => cp.Region)
                .Where(cp => cp.RegionId == Participant.RegionId)
                .OrderBy(cp => cp.Region.RegionName)
                .GroupBy(cp => cp.Region)
                .ToListAsync();

            ContactPersonsInRegion = RegionsWithContacts.SelectMany(group => group).ToList();
            RegionName = RegionsWithContacts.FirstOrDefault()?.Key.RegionName ?? "-";

            SelectedContactId = ContactPersonId > 0
                ? ContactPersonId
                : ContactPersonsInRegion.FirstOrDefault()?.ContactPersonId ?? 0;
            SelectedContact = ContactPersonsInRegion.FirstOrDefault(cp => cp.ContactPersonId == SelectedContactId);
        }

        /// <summary>
        /// Reads the WhatsApp group invite link from configuration ("WhatsAppGroupUrl").
        /// Only https links to chat.whatsapp.com or wa.me are used, so a typo or a
        /// tampered value can never turn the button into a link to another site.
        /// TODO(OQ-9): switch to one link per camp or region once the committee decides.
        /// </summary>
        private string? GetWhatsAppGroupUrl()
        {
            var raw = _configuration["WhatsAppGroupUrl"]?.Trim();
            if (string.IsNullOrEmpty(raw)
                || !Uri.TryCreate(raw, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !(uri.Host.Equals("chat.whatsapp.com", StringComparison.OrdinalIgnoreCase)
                     || uri.Host.Equals("wa.me", StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            return uri.AbsoluteUri;
        }

        private sealed record ProofCheck(byte[]? Content, string? Extension, string? Error);

        /// <summary>
        /// Validates the uploaded proof by size and by its actual content (magic bytes),
        /// not just the file name, so a renamed executable is rejected.
        /// </summary>
        private static async Task<ProofCheck> ValidateProofAsync(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                return new ProofCheck(null, null, "Bukti transfer wajib diunggah.");
            }
            if (file.Length > MaxProofBytes)
            {
                return new ProofCheck(null, null, "Ukuran file maksimal 5MB.");
            }

            var nameExt = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (nameExt is not (".jpg" or ".jpeg" or ".png" or ".pdf"))
            {
                return new ProofCheck(null, null, "Format bukti harus JPG, PNG, atau PDF.");
            }

            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer);
            var content = buffer.ToArray();

            var detectedExt = DetectProofExtension(content);
            if (detectedExt is null)
            {
                return new ProofCheck(null, null, "File bukti tidak valid. Unggah foto (JPG/PNG) atau PDF asli.");
            }

            // Store with the extension of the real content, never the user-supplied one.
            return new ProofCheck(content, detectedExt, null);
        }

        internal static string? DetectProofExtension(ReadOnlySpan<byte> content)
        {
            ReadOnlySpan<byte> jpeg = [0xFF, 0xD8, 0xFF];
            ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
            ReadOnlySpan<byte> pdf = "%PDF-"u8;

            if (content.StartsWith(jpeg)) return ".jpg";
            if (content.StartsWith(png)) return ".png";
            if (content.StartsWith(pdf)) return ".pdf";
            return null;
        }

        private string ProofsDirectory => Path.Combine(_env.ContentRootPath, "App_Data", "Proofs");

        private async Task<string> SaveProofAsync(byte[] content, string extension)
        {
            Directory.CreateDirectory(ProofsDirectory);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(ProofsDirectory, fileName);

            await System.IO.File.WriteAllBytesAsync(fullPath, content);

            return Path.Combine("App_Data", "Proofs", fileName);
        }

        private void DeleteProofQuietly(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            try
            {
                // Only ever delete inside App_Data/Proofs, whatever the stored path says.
                var fullPath = Path.Combine(ProofsDirectory, Path.GetFileName(relativePath));
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete proof file {Path}", relativePath);
            }
        }
    }
}
