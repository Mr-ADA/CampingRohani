namespace CampingRohani.Helper
{
    public static class WhatsAppFormat
    {
        /// <summary>
        /// Phone number in the form wa.me needs: digits only, country code first.
        /// "0812-3456", "+62 812 3456", "62812 3456" and "812 3456" all become "628123456".
        /// </summary>
        public static string Number(string? phone)
        {
            var digits = new string((phone ?? "").Where(char.IsAsciiDigit).ToArray());

            if (digits.StartsWith("620")) return "62" + digits[3..]; // "+62 0812..."
            if (digits.StartsWith('0')) return "62" + digits[1..];
            if (digits.StartsWith('8')) return "62" + digits;
            return digits;
        }
    }
}
