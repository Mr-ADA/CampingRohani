using System.Text;
using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Model;
using CampingRohani.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Pages.Admin.Payments
{
    /// <summary>UC-05 verification queue: Pending first, oldest first, with filters and CSV export.</summary>
    public class IndexModel : PageModel
    {
        public const int PageSize = 50;

        private readonly CampingRohaniContext _context;
        private readonly IPaymentReviewService _reviews;

        public IndexModel(CampingRohaniContext context, IPaymentReviewService reviews)
        {
            _context = context;
            _reviews = reviews;
        }

        // "Pending" (default), "Verified", "Rejected" or "All"
        [BindProperty(SupportsGet = true)]
        public string Status { get; set; } = "Pending";

        [BindProperty(SupportsGet = true)]
        public int? CampId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Q { get; set; }

        [BindProperty(SupportsGet = true, Name = "p")]
        public int PageNumber { get; set; } = 1;

        public List<Row> Rows { get; private set; } = new();
        public List<(int Id, string Name)> CampOptions { get; private set; } = new();
        public Dictionary<string, int> Counts { get; private set; } = new();
        public int TotalCount { get; private set; }
        public decimal TotalAmount { get; private set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

        [TempData]
        public string? FlashMessage { get; set; }

        public async Task OnGetAsync()
        {
            ViewData["Title"] = "Verifikasi Pembayaran";
            var venueId = User.GetVenueScope();

            CampOptions = (await _context.Camps.AsNoTracking()
                    .Where(c => venueId == null || c.VenueId == venueId)
                    .OrderBy(c => c.StartDate)
                    .Select(c => new { c.CampId, c.CampName })
                    .ToListAsync())
                .Select(c => (c.CampId, c.CampName))
                .ToList();

            // Tab counts ignore the status filter but respect camp + search.
            var baseQuery = Filter(_reviews.ScopedPayments(User).AsNoTracking(), includeStatus: false);
            var counts = await baseQuery.GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            Counts["Pending"] = counts.Where(c => c.Key == PaymentStatus.Pending).Sum(c => c.Count);
            Counts["Verified"] = counts.Where(c => c.Key is PaymentStatus.Verified or PaymentStatus.Success).Sum(c => c.Count);
            Counts["Rejected"] = counts.Where(c => c.Key == PaymentStatus.Rejected).Sum(c => c.Count);
            Counts["All"] = counts.Sum(c => c.Count);

            var query = Filter(_reviews.ScopedPayments(User).AsNoTracking(), includeStatus: true);
            TotalCount = await query.CountAsync();
            TotalAmount = await query.SumAsync(p => (decimal?)p.Amount) ?? 0;

            PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
            Rows = await Order(query)
                .Skip((PageNumber - 1) * PageSize)
                .Take(PageSize)
                .Select(ToRow)
                .ToListAsync();
        }

        /// <summary>CSV of the current filter (all pages). Opens in Excel / Google Sheets.</summary>
        public async Task<IActionResult> OnGetExportAsync()
        {
            var rows = await Order(Filter(_reviews.ScopedPayments(User).AsNoTracking(), includeStatus: true))
                .Select(ToRow)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", new[]
            {
                "ID Pembayaran", "ID Pendaftaran", "Nama Peserta", "No HP", "Camping", "Wilayah",
                "Jenis", "Jumlah", "Status", "Contact Person", "Bank", "Waktu Bayar",
                "Diperiksa Oleh", "Waktu Diperiksa", "Alasan Ditolak", "Catatan Peserta"
            }));
            foreach (var r in rows)
            {
                sb.AppendLine(string.Join(",", new[]
                {
                    Csv(r.PaymentId), Csv(r.RegistrationId), Csv(r.ParticipantName), Csv(r.Phone), Csv(r.CampName),
                    Csv(r.RegionName), Csv(AdminFormat.TypeText(r.Type)), r.Amount.ToString("0", System.Globalization.CultureInfo.InvariantCulture),
                    Csv(AdminFormat.StatusText(r.Status)), Csv(r.ContactPersonName), Csv(r.BankName),
                    Csv(r.PaymentTime.ToString("yyyy-MM-dd HH:mm")), Csv(r.Status == PaymentStatus.Pending ? "" : r.ReviewedByName),
                    Csv(r.Status == PaymentStatus.Pending ? "" : r.ReviewedTime?.ToString("yyyy-MM-dd HH:mm")),
                    Csv(r.RejectionReason), Csv(r.Notes)
                }));
            }

            // UTF-8 with BOM so Excel shows names with accents correctly.
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            var fileName = $"pembayaran-{Status.ToLowerInvariant()}-{DateTime.Now:yyyyMMdd-HHmm}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        private IQueryable<Payment> Filter(IQueryable<Payment> query, bool includeStatus)
        {
            if (includeStatus)
            {
                query = Status switch
                {
                    "Verified" => query.Where(p => p.Status == PaymentStatus.Verified || p.Status == PaymentStatus.Success),
                    "Rejected" => query.Where(p => p.Status == PaymentStatus.Rejected),
                    "All" => query,
                    _ => query.Where(p => p.Status == PaymentStatus.Pending)
                };
            }

            if (CampId is int campId)
            {
                query = query.Where(p => p.Registration!.CampId == campId);
            }

            if (!string.IsNullOrWhiteSpace(Q))
            {
                var q = Q.Trim();
                query = query.Where(p =>
                    p.PaymentId.Contains(q)
                    || p.RegistrationId.Contains(q)
                    || p.Registration!.Participant.Name.Contains(q)
                    || p.Registration!.Participant.Phone.Contains(q));
            }

            return query;
        }

        // Pending: oldest first (first come, first served). Others: newest first.
        private IQueryable<Payment> Order(IQueryable<Payment> query)
            => Status is "Pending" or "" or null
                ? query.OrderBy(p => p.PaymentTime)
                : query.OrderByDescending(p => p.PaymentTime);

        private static readonly System.Linq.Expressions.Expression<Func<Payment, Row>> ToRow = p => new Row
        {
            PaymentId = p.PaymentId,
            RegistrationId = p.RegistrationId,
            ParticipantName = p.Registration!.Participant.Name,
            Phone = p.Registration!.Participant.Phone,
            CampName = p.Registration!.Camp!.CampName,
            RegionName = p.Registration!.Participant.Region != null ? p.Registration!.Participant.Region.RegionName : "",
            Type = p.PaymentType,
            Amount = p.Amount,
            Status = p.Status,
            ContactPersonName = p.ContactPerson != null ? p.ContactPerson.Name : "",
            BankName = p.ContactPerson != null ? p.ContactPerson.BankName : "",
            PaymentTime = p.PaymentTime,
            ReviewedByName = p.ReviewedByName,
            ReviewedTime = p.ReviewedTime,
            RejectionReason = p.RejectionReason,
            Notes = p.Notes
        };

        // Quotes every value and neutralises spreadsheet formulas (=, +, -, @) from user-typed text.
        private static string Csv(string? value)
        {
            value ??= "";
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            {
                value = "'" + value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public string TabUrl(string status) => Url.Page("/Admin/Payments/Index", new { status, campId = CampId, q = Q }) ?? "#";

        public string PageUrl(int page) => Url.Page("/Admin/Payments/Index", new { status = Status, campId = CampId, q = Q, p = page }) ?? "#";

        public class Row
        {
            public string PaymentId { get; set; } = "";
            public string RegistrationId { get; set; } = "";
            public string ParticipantName { get; set; } = "";
            public string Phone { get; set; } = "";
            public string CampName { get; set; } = "";
            public string RegionName { get; set; } = "";
            public PaymentType Type { get; set; }
            public decimal Amount { get; set; }
            public PaymentStatus Status { get; set; }
            public string ContactPersonName { get; set; } = "";
            public string BankName { get; set; } = "";
            public DateTime PaymentTime { get; set; }
            public string? ReviewedByName { get; set; }
            public DateTime? ReviewedTime { get; set; }
            public string? RejectionReason { get; set; }
            public string? Notes { get; set; }
        }
    }
}
