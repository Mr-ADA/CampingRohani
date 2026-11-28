using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampingRohani.Model
{
    public class TransportSection
    {
        [Key]
        public int TransportSectionId { get; set; }

        // Many-to-one: Many transport sections belong to one camp
        public int CampId { get; set; }
        [ForeignKey(nameof(CampId))]
        public Camp Camp { get; set; } = null!;

        public string Name { get; set; } = "";
        public string Route { get; set; } = "";
        public string DeparturePoint { get; set; } = "";
        public DateTime DepartureTime { get; set; } = DateTime.UtcNow;
        public int Capacity { get; set; } = 0;

        // Pricing: Price = Cost * (1 + MarkupPercent/100)  (PRD BR-02, OQ-3)
        public decimal Cost { get; set; } = 0;
        public decimal MarkupPercent { get; set; } = 0;
        public decimal Price { get; set; } = 0;

        // PIC (plain text for now; replaced by a Users FK when Identity lands)
        public string PicName { get; set; } = "";
        public string PicPhone { get; set; } = "";

        // One-to-many: One section has many assigned participants
        public ICollection<Participant> Participants { get; set; } = new List<Participant>();

        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedTime { get; set; } = DateTime.UtcNow;
    }
}
