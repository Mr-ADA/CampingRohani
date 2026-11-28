using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampingRohani.Model
{
    public class Payment
    {
        [Key]
        public string PaymentId { get; set; } = "";
        public int IdNum { get; set; } = 0;
        // Many-to-one: Many payments belong to one registration
        public string RegistrationId { get; set; } = "";
        [ForeignKey(nameof(RegistrationId))]
        public Registration? Registration { get; set; }

        // Optional: the contact person who receives this transfer (nullable until payment is submitted)
        public int? ContactPersonId { get; set; }
        [ForeignKey(nameof(ContactPersonId))]
        public ContactPerson? ContactPerson { get; set; }

        public decimal Amount { get; set; } = 0;
        public PaymentType PaymentType { get; set; }
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public string? DirectoryProofImage { get; set; }
        public string? Notes { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime PaymentTime { get; set; } = DateTime.UtcNow;
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;
    }
}
