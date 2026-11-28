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
    public class PaymentPageModel : PageModel
    {
        private readonly ILogger<PaymentPageModel> _logger;
        private readonly CampingRohaniContext _context;
        private readonly ICounterService _counterService;
        private readonly IWebHostEnvironment _env;

        public PaymentPageModel(
            ILogger<PaymentPageModel> logger,
            CampingRohaniContext context,
            ICounterService counterService,
            IWebHostEnvironment env)
        {
            _logger = logger;
            _context = context;
            _counterService = counterService;
            _env = env;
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

        public string? SuccessMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync()
        {
            ViewData["ThinFooter"] = true;

            try
            {
                await LoadAsync();
            }
            catch (Exception ex)
            {
                ClsHelper.LogError(ex, "Error loading payment page");
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            ViewData["ThinFooter"] = true;

            try
            {
                await LoadAsync();

                if (Registration is null || Camp is null)
                {
                    return NotFound();
                }

                var isFull = string.Equals(SelectedPaymentType, nameof(Model.PaymentType.Full), StringComparison.OrdinalIgnoreCase);
                var isDp = string.Equals(SelectedPaymentType, nameof(Model.PaymentType.DP), StringComparison.OrdinalIgnoreCase);

                if (!isFull && !isDp)
                {
                    ErrorMessage = "Jenis pembayaran tidak valid.";
                    return Page();
                }

                // Full payment = fixed camp price; DP = user-entered amount.
                var finalAmount = isFull ? Camp.Price : Amount;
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

                if (ProofImage is null || ProofImage.Length == 0)
                {
                    ErrorMessage = "Bukti transfer wajib diunggah.";
                    return Page();
                }
                if (ProofImage.Length > 5 * 1024 * 1024)
                {
                    ErrorMessage = "Ukuran file maksimal 5MB.";
                    return Page();
                }

                var ext = Path.GetExtension(ProofImage.FileName).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".pdf")
                {
                    ErrorMessage = "Format bukti harus JPG, PNG, atau PDF.";
                    return Page();
                }

                var proofPath = await SaveProofAsync(ProofImage);
                var paymentType = isFull ? Model.PaymentType.Full : Model.PaymentType.DP;
                var note = string.IsNullOrWhiteSpace(Notes) ? null : Notes;

                // First real submission updates the "NotPaid" placeholder in place;
                // subsequent payment types add a new record.
                var placeholder = Registration.Payments
                    .FirstOrDefault(p => p.PaymentType == Model.PaymentType.NotPaid);

                if (placeholder is not null)
                {
                    placeholder.PaymentType = paymentType;
                    placeholder.Amount = finalAmount;
                    placeholder.ContactPersonId = contactPerson.ContactPersonId;
                    placeholder.Notes = note;
                    placeholder.DirectoryProofImage = proofPath;
                    placeholder.Status = PaymentStatus.Pending;
                    placeholder.PaymentTime = DateTime.Now;
                    placeholder.UpdatedTime = DateTime.Now;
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
                        DirectoryProofImage = proofPath,
                        Notes = note,
                        PaymentTime = DateTime.Now,
                        CreatedTime = DateTime.Now,
                        UpdatedTime = DateTime.Now
                    };

                    _context.Payments.Add(payment);
                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();
                }

                SuccessMessage = "Pembayaran berhasil dikirim. Menunggu verifikasi panitia.";
                await LoadAsync();
                return Page();
            }
            catch (Exception ex)
            {
                ClsHelper.LogError(ex, "Error processing payment");
                ErrorMessage = "Terjadi kesalahan saat memproses pembayaran. Silakan coba lagi.";
                return Page();
            }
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
                var startText = Camp.StartDate.ToString(sameMonth ? "dd" : "dd MMM", new CultureInfo("id-ID"));
                var endText = Camp.EndDate.ToString("dd MMMM yyyy", new CultureInfo("id-ID"));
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

        private async Task<string> SaveProofAsync(IFormFile file)
        {
            var proofsDir = Path.Combine(_env.ContentRootPath, "App_Data", "Proofs");
            Directory.CreateDirectory(proofsDir);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(proofsDir, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return Path.Combine("App_Data", "Proofs", fileName);
        }
    }
}
