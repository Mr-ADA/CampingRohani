using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampingRohani.Model
{
    public class Camp
    {
        [Key]
        public int CampId { get; set; }
        //CAMPING ROHANI SD 2026, CAMPING ROHANI SMP-SMA 2026, CAMPING ROHANI MAHASISWA 2026
        public string CampName { get; set; } = "";
        // Site + category + 2-digit year: TGMH27, TGSD27, TGSW27 (Tumpang), CESW27 (Cikanyere).
        // Prefix of every registration code. Required, unique, and fixed once registration opens.
        public string CampCode { get; set; } = "";
        public decimal Price { get; set; } = 0;
        public string CampLocation { get; set; } = "";
        public string CampTheme { get; set; } = "";
        public string ParticipantCategory { get; set; } = "";
        public bool IsRegistrationOpen { get; set; } = true;
        /// <summary>The one rule for "can people register now?": opened by the committee and not started yet.</summary>
        [NotMapped]
        public bool AcceptsRegistration => IsRegistrationOpen && StartDate > DateTime.UtcNow;
        // Venue (Tumpang, Cikanyere, Bandol, ...). Nullable so existing rows stay valid;
        // the startup seeder assigns camps without a venue to the default venue.
        public int? VenueId { get; set; }
        [ForeignKey(nameof(VenueId))]
        public Venue? Venue { get; set; }
        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
        public ICollection<Region> Regions { get; set; } = new List<Region>();
        public ICollection<TransportSection> TransportSections { get; set; } = new List<TransportSection>();
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime EndDate { get; set; } = DateTime.UtcNow;
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;
    }
} 
