namespace CampingRohani.Helper
{
    /// <summary>
    /// Registration code format: {CampCode}-{running number}, e.g. "TGMH27-0001".
    /// CampCode = site (TG = Tumpang, CE = Cikanyere) + category (MH, SD, SW) + 2-digit year.
    /// The code only identifies a registration. It is guessable, so it must never grant access by itself.
    /// </summary>
    public static class RegistrationCode
    {
        public static string Create(string campCode, int runningNumber)
        {
            if (string.IsNullOrWhiteSpace(campCode))
            {
                throw new InvalidOperationException("CampCode is empty. Set it on the camp (e.g. TGMH27) before accepting registrations.");
            }

            return $"{campCode.Trim().ToUpperInvariant()}-{runningNumber:D4}";
        }

        /// <summary>
        /// What people type, reduced to letters and digits in upper case:
        /// "tgmh27 0001", "TGMH270001" and "TGMH27-0001" all become "TGMH270001".
        /// </summary>
        public static string Compact(string? input)
            => new string((input ?? "").Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
    }
}
