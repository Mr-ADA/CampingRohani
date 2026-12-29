using CampingRohani.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani.Data
{
    /// <summary>
    /// Seeds staff roles, the default venue, and staff accounts. Safe to run on every start.
    ///  - Roles and the default venue ("tumpang"): every environment.
    ///  - First super-admin: only when "SeedSuperAdmin:Email" and "SeedSuperAdmin:Password" are set
    ///    (User Secrets in dev, environment variables in production). Change the password after first login.
    ///  - Test admin account: Development only (see DevAdminEmail / DevAdminPassword).
    /// </summary>
    public class IdentitySeeder
    {
        public const string DefaultVenueCode = "tumpang";

        // Development-only test account. Never created outside the Development environment.
        public const string DevAdminEmail = "admin@campingrohani.test";
        public const string DevAdminPassword = "Tumpang2027!";

        private readonly CampingRohaniContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _env;
        private readonly ILogger<IdentitySeeder> _logger;

        public IdentitySeeder(
            CampingRohaniContext context,
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            IHostEnvironment env,
            ILogger<IdentitySeeder> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _env = env;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            foreach (var role in AppRoles.All)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var venue = await EnsureDefaultVenueAsync();

            var superEmail = _configuration["SeedSuperAdmin:Email"];
            var superPassword = _configuration["SeedSuperAdmin:Password"];
            if (!string.IsNullOrWhiteSpace(superEmail) && !string.IsNullOrWhiteSpace(superPassword))
            {
                await EnsureUserAsync(superEmail, superPassword,
                    _configuration["SeedSuperAdmin:FullName"] ?? "Super Admin", AppRoles.SuperAdmin, venueId: null);
            }

            if (_env.IsDevelopment())
            {
                await EnsureUserAsync(DevAdminEmail, DevAdminPassword, "Admin Tumpang (Test)", AppRoles.Admin, venue.VenueId);
            }
        }

        private async Task<Venue> EnsureDefaultVenueAsync()
        {
            var venue = await _context.Venues.FirstOrDefaultAsync(v => v.Code == DefaultVenueCode);
            if (venue is null)
            {
                venue = new Venue { Code = DefaultVenueCode, Name = "Pertapaan Karmel Tumpang, Malang" };
                _context.Venues.Add(venue);
                await _context.SaveChangesAsync();
            }

            // Camps created before venues existed belong to Tumpang.
            var orphanCamps = await _context.Camps.Where(c => c.VenueId == null).ToListAsync();
            if (orphanCamps.Count > 0)
            {
                foreach (var camp in orphanCamps)
                {
                    camp.VenueId = venue.VenueId;
                }
                await _context.SaveChangesAsync();
                _logger.LogInformation("Assigned {Count} camp(s) to venue {Venue}", orphanCamps.Count, venue.Code);
            }

            return venue;
        }

        private async Task EnsureUserAsync(string email, string password, string fullName, string role, int? venueId)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = fullName,
                    VenueId = venueId,
                    IsActive = true
                };

                var created = await _userManager.CreateAsync(user, password);
                if (!created.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create seed account {email}: {string.Join("; ", created.Errors.Select(e => e.Description))}");
                }
                _logger.LogInformation("Seeded staff account {Email} ({Role})", email, role);
            }

            if (!await _userManager.IsInRoleAsync(user, role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }
        }
    }
}
