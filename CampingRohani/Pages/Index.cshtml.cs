using CampingRohani.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Services;

namespace CampingRohani.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        public const string CheckNoticeKey = "CheckNotice";

        private readonly CampingRohaniContext _context;
        private readonly IRegistrationAccess _access;
        public List<ContactPerson> ContactPersons { get; private set; } = new();
        public List<Camp> Camps { get; private set; } = new();

        [BindProperty(SupportsGet = true)]
        public string SearchRegion { get; set; } = string.Empty;

        // Submitted by POST only, so phone numbers stay out of URLs, browser history and server logs.
        [BindProperty]
        public string? SearchPhone { get; set; }

        [BindProperty]
        public string? SearchRegistrationId { get; set; }

        // Shown when the payment page sent the visitor here to identify themselves first.
        public string? CheckNotice { get; private set; }

        public bool LookupPerformed { get; private set; }
        public bool LookupNotFound { get; private set; }
        public LookupResult? Lookup { get; private set; }

        public IndexModel(ILogger<IndexModel> logger, CampingRohaniContext context, IRegistrationAccess access)
        {
            _logger = logger;
            _context = context;
            _access = access;
        }

        public async Task OnGetAsync()
        {
            CheckNotice = TempData[CheckNoticeKey] as string;
            await LoadPageAsync();
        }

        public async Task OnPostCheckAsync()
        {
            await LoadPageAsync();
            await PerformLookupAsync();
        }

        private async Task LoadPageAsync()
        {
            ViewData["BodyClass"] = "home-page";

            IQueryable<ContactPerson> contactQuery = _context.ContactPersons
                .AsNoTracking()
                .Include(contactPerson => contactPerson.Region);

            if (!string.IsNullOrWhiteSpace(SearchRegion))
            {
                var searchValue = SearchRegion.Trim();
                contactQuery = contactQuery.Where(contactPerson =>
                    EF.Functions.Like(
                        contactPerson.Region.RegionName,
                        $"%{searchValue}%"));
            }

            ContactPersons = await contactQuery
            .OrderBy(contactPerson => contactPerson.Region.RegionName)
            .ThenBy(contactPerson => contactPerson.Name)
            .ToListAsync();

            Camps = await _context.Camps.
                AsNoTracking()
                .OrderBy(camp => camp.StartDate)
                .ToListAsync();
        }

        /// <summary>
        /// "Cek Pendaftaran" lookup: find a registration by registration id,
        /// then verify the phone matches (normalized digits, prefix-tolerant).
        /// </summary>
        private async Task PerformLookupAsync()
        {
            var phone = (SearchPhone ?? "").Trim();
            var code = RegistrationCode.Compact(SearchRegistrationId);

            if (phone.Length == 0 || code.Length == 0)
            {
                return;
            }

            LookupPerformed = true;

            var registration = await _context.Registrations
                .AsNoTracking()
                .Include(r => r.Participant)
                .Include(r => r.Camp)
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.RegistrationId.Replace("-", "") == code);

            if (registration is null || !PhonesMatch(registration.Participant.Phone, phone))
            {
                LookupNotFound = true;
                return;
            }

            // Code + phone match: this browser may now open the payment page.
            _access.Grant(registration.RegistrationId);

            // Ignore the "NotPaid" placeholder when describing the latest payment.
            var realPayments = registration.Payments
                .Where(p => p.PaymentType != PaymentType.NotPaid)
                .ToList();

            var latestPayment = realPayments
                .OrderByDescending(p => p.PaymentTime)
                .FirstOrDefault();

            // Camp-fee payments (DP / Full) count toward "paid" as soon as they are
            // submitted, unless the committee rejected them. This matches the payment
            // page's remaining balance; the part still awaiting verification is shown
            // separately so the participant knows it is not confirmed yet.
            var campFeePayments = realPayments
                .Where(p => p.PaymentType is PaymentType.DP or PaymentType.Full
                    && p.Status != PaymentStatus.Rejected)
                .ToList();

            var totalPaid = campFeePayments.Sum(p => p.Amount);
            var pendingAmount = campFeePayments
                .Where(p => p.Status == PaymentStatus.Pending)
                .Sum(p => p.Amount);

            var campPrice = registration.Camp?.Price ?? 0;
            var remaining = Math.Max(campPrice - totalPaid, 0);

            string statusText;
            string statusClass;
            if (latestPayment is null)
            {
                statusText = "Belum Dibayar";
                statusClass = "notpaid";
            }
            else if (latestPayment.Status == PaymentStatus.Rejected)
            {
                statusText = "Ditolak";
                statusClass = "rejected";
            }
            else if (latestPayment.Status == PaymentStatus.Pending)
            {
                statusText = "Menunggu Verifikasi";
                statusClass = "pending";
            }
            else if (remaining > 0)
            {
                // Verified, but only part of the camp fee has been paid (e.g. a DP).
                statusText = "DP Diterima, Belum Lunas";
                statusClass = "pending";
            }
            else
            {
                statusText = "Diterima / Lunas";
                statusClass = "success";
            }

            var paymentTypeText = latestPayment?.PaymentType switch
            {
                PaymentType.Full => "Pembayaran Penuh",
                PaymentType.DP => "DP",
                PaymentType.Transportation => "Transportasi",
                PaymentType.CancelFull or PaymentType.CancelDP or PaymentType.CancelTransportation => "Pengembalian Dana",
                _ => "Belum Ada Pembayaran"
            };

            Lookup = new LookupResult
            {
                ParticipantName = registration.Participant.Name,
                RegistrationId = registration.RegistrationId,
                CampName = registration.Camp?.CampName ?? "-",
                StatusText = statusText,
                StatusClass = statusClass,
                PaymentTypeText = paymentTypeText,
                CampPrice = campPrice,
                TotalPaid = totalPaid,
                PendingAmount = pendingAmount,
                Remaining = remaining
            };
        }

        /// <summary>
        /// Phone match that tolerates formatting differences ("+62", "62", "0", spaces, dashes):
        /// compares the digits; if full numbers differ, compares the last 9 digits.
        /// </summary>
        private static bool PhonesMatch(string stored, string input)
        {
            static string Digits(string s) => new string(s.Where(char.IsDigit).ToArray());

            var a = Digits(stored);
            var b = Digits(input);

            if (a.Length == 0 || b.Length == 0)
            {
                return false;
            }
            if (a == b)
            {
                return true;
            }

            var tailA = a.Length > 9 ? a[^9..] : a;
            var tailB = b.Length > 9 ? b[^9..] : b;
            return tailA == tailB;
        }

        public class LookupResult
        {
            public string ParticipantName { get; set; } = "";
            public string RegistrationId { get; set; } = "";
            public string CampName { get; set; } = "-";
            public string StatusText { get; set; } = "";
            public string StatusClass { get; set; } = "";
            public string PaymentTypeText { get; set; } = "";
            public decimal CampPrice { get; set; }
            // DP + Full payments submitted and not rejected (includes PendingAmount).
            public decimal TotalPaid { get; set; }
            // Part of TotalPaid still waiting for committee verification.
            public decimal PendingAmount { get; set; }
            public decimal Remaining { get; set; }
        }
    }
}
