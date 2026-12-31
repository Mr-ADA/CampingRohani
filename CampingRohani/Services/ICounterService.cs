namespace CampingRohani.Services
{
    /// <summary>
    /// Generates sequential, collision-free business IDs using database-backed counters.
    /// </summary>
    public interface ICounterService
    {
        /// <summary>Per-camp registration code, e.g. "TGMH27-0001".</summary>
        Task<(string RegistrationId, int RunningNumber)> NextRegistrationAsync(int campId, string campCode);

        /// <summary>Per-camp-per-day payment id, e.g. "01201120260001".</summary>
        Task<(string PaymentId, int RunningNumber)> NextPaymentAsync(int campId);

        /// <summary>Per-year participant id, e.g. "P20260001".</summary>
        Task<(string ParticipantId, int RunningNumber)> NextParticipantAsync(int year);
    }
}
