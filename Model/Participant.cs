using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampingRohani.Model
{

    public class Participant
    {
        [Key]
        public string ParticipantId { get; set; } = "";
        public int IdNum { get; set; } = 0;

        // One-to-many: One participant can register for multiple camps (one per camp)
        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();

        // Many-to-one: Many participants belong to one region
        public int RegionId { get; set; }
        [ForeignKey(nameof(RegionId))]
        public Region? Region { get; set; }

        // Many-to-one: Optional transport section assignment
        public int? TransportSectionId { get; set; }
        [ForeignKey(nameof(TransportSectionId))]
        public TransportSection? TransportSection { get; set; }

        [MaxLength(200)]
        public string Name { get; set; } = "";
        public int Age { get; set; } = 0;
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public string Parish { get; set; } = "";

        [MaxLength(2000)]
        public string AdditionalDescription { get; set; } = "";

        public DateTime RegistrationTime { get; set; } = DateTime.UtcNow;
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;
    }
}
