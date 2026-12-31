using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace CampingRohani.Services
{
    /// <summary>
    /// Remembers which registrations this browser may open on the payment page.
    /// Access is granted after registering, or after "Cek Pendaftaran" matched code + phone.
    /// </summary>
    public interface IRegistrationAccess
    {
        void Grant(string registrationId);
        bool IsGranted(string? registrationId);
    }

    /// <summary>
    /// Stores the grants in an encrypted, tamper-proof cookie that expires after <see cref="Lifetime"/>.
    /// The expiry is also inside the encrypted value, so keeping an old cookie doesn't extend it.
    /// </summary>
    public class RegistrationAccess : IRegistrationAccess
    {
        public const string CookieName = "CampRohani.Registration";
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(2);

        // A parent may register several children in one sitting; keep the most recent ones.
        private const int MaxRegistrations = 5;

        private readonly IHttpContextAccessor _http;
        private readonly ITimeLimitedDataProtector _protector;
        private readonly IHostEnvironment _env;

        public RegistrationAccess(IHttpContextAccessor http, IDataProtectionProvider provider, IHostEnvironment env)
        {
            _http = http;
            _protector = provider.CreateProtector("CampingRohani.RegistrationAccess.v1").ToTimeLimitedDataProtector();
            _env = env;
        }

        public void Grant(string registrationId)
        {
            var ids = Read()
                .Where(id => !Same(id, registrationId))
                .Append(registrationId)
                .TakeLast(MaxRegistrations);

            _http.HttpContext!.Response.Cookies.Append(CookieName, _protector.Protect(string.Join('\n', ids), Lifetime), new CookieOptions
            {
                HttpOnly = true,
                // HTTPS-only outside Development, same rule as the staff cookie.
                Secure = !_env.IsDevelopment() || _http.HttpContext.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                MaxAge = Lifetime
            });
        }

        public bool IsGranted(string? registrationId)
            => !string.IsNullOrWhiteSpace(registrationId) && Read().Any(id => Same(id, registrationId));

        private string[] Read()
        {
            var cookie = _http.HttpContext?.Request.Cookies[CookieName];
            if (string.IsNullOrEmpty(cookie))
            {
                return [];
            }

            try
            {
                return _protector.Unprotect(cookie).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            }
            catch (CryptographicException)
            {
                return []; // expired or tampered with
            }
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
