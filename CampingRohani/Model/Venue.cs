using System.ComponentModel.DataAnnotations;

namespace CampingRohani.Model
{
    /// <summary>
    /// A camp venue (Tumpang, Cikanyere, Bandol, ...). Reserved for the planned per-venue
    /// subdomains (tumpang.campingrohani.com, ...). Camps belong to a venue, and a staff
    /// account can be limited to one venue (AppUser.VenueId) or see all venues (null).
    /// </summary>
    public class Venue
    {
        [Key]
        public int VenueId { get; set; }

        // Short lowercase code, also the future subdomain: "tumpang", "cikanyere", "bandol".
        [MaxLength(50)]
        public string Code { get; set; } = "";

        [MaxLength(200)]
        public string Name { get; set; } = "";

        public ICollection<Camp> Camps { get; set; } = new List<Camp>();
        public DateTime CreatedTime { get; set; } = DateTime.Now;
        public DateTime UpdatedTime { get; set; } = DateTime.Now;
    }
}
