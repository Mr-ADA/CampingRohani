using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampingRohani.Middleware
{
    /// <summary>
    /// Limits form submissions (POST) per IP address and page. Opening pages is never limited.
    /// Behind a reverse proxy, forwarded headers must be configured first, otherwise every
    /// visitor shares the proxy's IP address (Documentations/08).
    /// </summary>
    public static class PublicFormRateLimit
    {
        // Submissions allowed per minute. Families and parishes often share one IP address,
        // so registration and payment are more generous than the two "guessing" forms.
        private static readonly Dictionary<string, int> PerMinute = new(StringComparer.OrdinalIgnoreCase)
        {
            ["/Index"] = 10,            // Cek Pendaftaran
            ["/Admin/Login"] = 10,
            ["/RegistrationPage"] = 20,
            ["/PaymentPage"] = 20
        };

        public static IServiceCollection AddPublicFormRateLimit(this IServiceCollection services)
            => services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, cancellationToken) =>
                {
                    var response = context.HttpContext.Response;
                    response.Headers.RetryAfter = "60";
                    response.ContentType = "text/plain; charset=utf-8";
                    await response.WriteAsync("Terlalu banyak percobaan. Tunggu satu menit, lalu coba lagi.", cancellationToken);
                };

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                {
                    // Use the matched page, not the URL: "/" and "/Index" are the same form.
                    var page = http.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath;
                    if (!HttpMethods.IsPost(http.Request.Method) || page is null || !PerMinute.TryGetValue(page, out var limit))
                    {
                        return RateLimitPartition.GetNoLimiter("");
                    }

                    return RateLimitPartition.GetFixedWindowLimiter(
                        $"{page}|{http.Connection.RemoteIpAddress}",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
                });
            });
    }
}
