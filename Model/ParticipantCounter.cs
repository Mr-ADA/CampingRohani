using System.ComponentModel.DataAnnotations;

namespace CampingRohani.Model
{
    /// <summary>
    /// Running-number counter for participant ids. One independent sequence per year.
    /// Format: P{Year}{LastRunningNumber:D4}, e.g. P20260001.
    /// </summary>
    public class ParticipantCounter
    {
        [Key]
        public int Year { get; set; }

        public int LastRunningNumber { get; set; }
    }
}
