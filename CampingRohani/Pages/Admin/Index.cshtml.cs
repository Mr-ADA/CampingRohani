using CampingRohani.Data;
using CampingRohani.Model;
using CampingRohani.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Pages.Admin
{
    /// <summary>
    /// One dashboard for every staff role. Admin roles see payment and registration numbers;
    /// Suster / Transport PIC will get their own sections here later.
    /// </summary>
    public class IndexModel : PageModel
    {
        private readonly CampingRohaniContext _context;
        private readonly IPaymentReviewService _reviews;

        public IndexModel(CampingRohaniContext context, IPaymentReviewService reviews)
        {
            _context = context;
            _reviews = reviews;
        }

        public bool IsAdmin { get; private set; }
        public string? VenueName { get; private set; }

        public int PendingCount { get; private set; }
        public decimal PendingAmount { get; private set; }
        public decimal VerifiedAmount { get; private set; }
        public int VerifiedCount { get; private set; }
        public int RejectedCount { get; private set; }
        public int RegistrationCount { get; private set; }
        public int FullyPaidCount { get; private set; }

        public List<CampRow> Camps { get; private set; } = new();
        public List<AdminAuditLog> RecentActions { get; private set; } = new();

        public async Task OnGetAsync()
        {
            ViewData["Title"] = "Dashboard";
            IsAdmin = User.IsInRole(AppRoles.SuperAdmin) || User.IsInRole(AppRoles.Master) || User.IsInRole(AppRoles.Admin);

            var venueId = User.GetVenueScope();
            VenueName = venueId is null
                ? null
                : await _context.Venues.AsNoTracking().Where(v => v.VenueId == venueId).Select(v => v.Name).FirstOrDefaultAsync();

            if (!IsAdmin)
            {
                return;
            }

            var payments = _reviews.ScopedPayments(User).AsNoTracking();

            var byStatus = await payments
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Amount = g.Sum(p => p.Amount) })
                .ToListAsync();

            PendingCount = byStatus.Where(s => s.Status == PaymentStatus.Pending).Sum(s => s.Count);
            PendingAmount = byStatus.Where(s => s.Status == PaymentStatus.Pending).Sum(s => s.Amount);
            VerifiedCount = byStatus.Where(s => s.Status is PaymentStatus.Verified or PaymentStatus.Success).Sum(s => s.Count);
            VerifiedAmount = byStatus.Where(s => s.Status is PaymentStatus.Verified or PaymentStatus.Success).Sum(s => s.Amount);
            RejectedCount = byStatus.Where(s => s.Status == PaymentStatus.Rejected).Sum(s => s.Count);

            var camps = await _context.Camps
                .AsNoTracking()
                .Where(c => venueId == null || c.VenueId == venueId)
                .OrderBy(c => c.StartDate)
                .Select(c => new { c.CampId, c.CampName, c.Price, c.IsRegistrationOpen })
                .ToListAsync();

            // Verified camp-fee money per registration (DP + Full).
            var registrations = await _context.Registrations
                .AsNoTracking()
                .Where(r => venueId == null || r.Camp!.VenueId == venueId)
                .Select(r => new
                {
                    r.CampId,
                    Verified = r.Payments
                        .Where(p => (p.PaymentType == PaymentType.DP || p.PaymentType == PaymentType.Full)
                            && (p.Status == PaymentStatus.Verified || p.Status == PaymentStatus.Success))
                        .Sum(p => (decimal?)p.Amount) ?? 0,
                    HasPending = r.Payments.Any(p => p.Status == PaymentStatus.Pending && p.PaymentType != PaymentType.NotPaid)
                })
                .ToListAsync();

            Camps = camps.Select(c =>
            {
                var regs = registrations.Where(r => r.CampId == c.CampId).ToList();
                return new CampRow
                {
                    CampName = c.CampName,
                    IsOpen = c.IsRegistrationOpen,
                    Price = c.Price,
                    Registrations = regs.Count,
                    FullyPaid = regs.Count(r => c.Price > 0 && r.Verified >= c.Price),
                    PartlyPaid = regs.Count(r => r.Verified > 0 && r.Verified < c.Price),
                    WaitingVerification = regs.Count(r => r.HasPending),
                    VerifiedAmount = regs.Sum(r => r.Verified)
                };
            }).ToList();

            RegistrationCount = Camps.Sum(c => c.Registrations);
            FullyPaidCount = Camps.Sum(c => c.FullyPaid);

            var scopedIds = payments.Select(p => p.PaymentId);
            RecentActions = await _context.AdminAuditLogs
                .AsNoTracking()
                .Where(a => a.EntityType == nameof(Payment) && scopedIds.Contains(a.EntityId))
                .OrderByDescending(a => a.CreatedTime)
                .Take(8)
                .ToListAsync();
        }

        public class CampRow
        {
            public string CampName { get; set; } = "";
            public bool IsOpen { get; set; }
            public decimal Price { get; set; }
            public int Registrations { get; set; }
            public int FullyPaid { get; set; }
            public int PartlyPaid { get; set; }
            public int WaitingVerification { get; set; }
            public decimal VerifiedAmount { get; set; }
        }
    }
}
