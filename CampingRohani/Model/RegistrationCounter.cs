using System.ComponentModel.DataAnnotations;

namespace CampingRohani.Model
{
    /// <summary>
    /// Running-number counter for registration codes. One independent sequence per camp.
    /// Format: {CampCode}-{LastRunningNumber:D4}, e.g. TGMH27-0001.
    /// </summary>
    public class RegistrationCounter
    {
        [Key]
        public int CampId { get; set; }

        public int LastRunningNumber { get; set; }
    }
}
