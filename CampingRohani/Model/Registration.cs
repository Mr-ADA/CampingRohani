using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampingRohani.Model
{
    public class Registration
    {
        [Key] //CampCode + "-" + running number (4 digits), e.g. TGMH27-0001. See Helper/RegistrationCode
        public required string RegistrationId { get; set; } = "";
        // Many-to-one: Many registrations point to one participant
        public required string ParticipantId { get; set; } = "";
        [ForeignKey(nameof(ParticipantId))]
        public required Participant Participant { get; set; } = null!;
        // One-to-many: One registration can have many payments (DP, Full, Transport, ...)
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        // Many-to-one: Many registrations point to one camp
        public int CampId { get; set; }
        [ForeignKey(nameof(CampId))]
        public Camp? Camp { get; set; }
        // Many-to-many: A registration can have multiple contact persons
        public ICollection<RegistrationContactPerson> ContactPersonAssignments { get; set; } = new List<RegistrationContactPerson>();
        public DateTime RegistrationTime { get; set; } = DateTime.UtcNow;
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;
    }
}
