using System.Security.Claims;
using CampingRohani.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CampingRohani.Services
{
    /// <summary>
    /// Puts the staff member's display name and venue scope into the login cookie,
    /// so pages don't need a database round-trip to know them.
    /// </summary>
    public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, IdentityRole>
    {
        public AppClaimsPrincipalFactory(
            UserManager<AppUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            identity.AddClaim(new Claim(AppClaims.FullName,
                string.IsNullOrWhiteSpace(user.FullName) ? (user.Email ?? user.UserName ?? "") : user.FullName));
            if (user.VenueId is int venueId)
            {
                identity.AddClaim(new Claim(AppClaims.VenueId, venueId.ToString()));
            }
            return identity;
        }
    }

    public static class StaffClaimsExtensions
    {
        public static string GetFullName(this ClaimsPrincipal user)
            => user.FindFirstValue(AppClaims.FullName) ?? user.Identity?.Name ?? "";

        public static string GetUserId(this ClaimsPrincipal user)
            => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        /// <summary>
        /// The venue this account is limited to, or null for an account that sees every venue.
        /// SuperAdmin always sees every venue.
        /// </summary>
        public static int? GetVenueScope(this ClaimsPrincipal user)
        {
            if (user.IsInRole(AppRoles.SuperAdmin))
            {
                return null;
            }
            return int.TryParse(user.FindFirstValue(AppClaims.VenueId), out var id) ? id : null;
        }
    }
}
