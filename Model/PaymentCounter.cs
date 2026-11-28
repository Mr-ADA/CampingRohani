using System.ComponentModel.DataAnnotations;

namespace CampingRohani.Model
{
    /// <summary>
    /// Running-number counter for payment ids. One independent sequence per camp per day.
    /// Format: {CampId:D2}{CounterDate:ddMMyyyy}{LastRunningNumber:D4}, e.g. 01201120260001.
    /// </summary>
    public class PaymentCounter
    {
        [Key]
        public int CampId { get; set; }

        [Key]
        public DateOnly CounterDate { get; set; }

        public int LastRunningNumber { get; set; }
    }
}
