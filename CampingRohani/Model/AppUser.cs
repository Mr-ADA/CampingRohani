using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace CampingRohani.Model
{
    /// <summary>
    /// Staff account (committee / IT team). Participants never log in.
    /// Accounts are created by the seeder or a super-admin; there is no public sign-up.
    /// </summary>
    public class AppUser : IdentityUser
    {
        [MaxLength(200)]
        public string FullName { get; set; } = "";

        // null = all venues (super-admin / IT team); otherwise only this venue's camps.
        public int? VenueId { get; set; }
        [ForeignKey(nameof(VenueId))]
        public Venue? Venue { get; set; }

        // Disabled accounts cannot log in, but stay in the database for the audit trail.
        public bool IsActive { get; set; } = true;

        public DateTime? LastLoginTime { get; set; }
        public DateTime CreatedTime { get; set; } = DateTime.Now;
        public DateTime UpdatedTime { get; set; } = DateTime.Now;
    }
}
