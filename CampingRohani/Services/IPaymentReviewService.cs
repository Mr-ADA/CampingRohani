using System.Security.Claims;
using CampingRohani.Model;

namespace CampingRohani.Services
{
    public interface IPaymentReviewService
    {
        /// <summary>Payments a staff member may see (venue scope applied). Excludes the NotPaid placeholder.</summary>
        IQueryable<Payment> ScopedPayments(ClaimsPrincipal staff);

        Task<ReviewResult> VerifyAsync(string paymentId, ClaimsPrincipal staff, string? ipAddress);

        Task<ReviewResult> RejectAsync(string paymentId, string reason, ClaimsPrincipal staff, string? ipAddress);
    }

    public sealed record ReviewResult(bool Success, string Message)
    {
        public static ReviewResult Ok(string message) => new(true, message);
        public static ReviewResult Fail(string message) => new(false, message);
    }
}
