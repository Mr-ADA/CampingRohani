using System.Globalization;
using CampingRohani.Model;

namespace CampingRohani.Helper
{
    /// <summary>Display helpers shared by the admin pages.</summary>
    public static class AdminFormat
    {
        private static readonly CultureInfo IdCulture = new("id-ID");

        public static string Rupiah(decimal amount) => "Rp" + amount.ToString("N0", IdCulture);

        // Payment times are stored with DateTime.Now (server local time, WIB on the committee's server).
        public static string When(DateTime value) => value.ToString("dd MMM yyyy, HH:mm", IdCulture);

        public static string When(DateTime? value) => value is null ? "-" : When(value.Value);

        public static string StatusText(PaymentStatus status) => status switch
        {
            PaymentStatus.Pending => "Menunggu verifikasi",
            PaymentStatus.Verified => "Terverifikasi",
            PaymentStatus.Success => "Terverifikasi",
            PaymentStatus.Rejected => "Ditolak",
            _ => status.ToString()
        };

        public static string StatusClass(PaymentStatus status) => status switch
        {
            PaymentStatus.Pending => "pending",
            PaymentStatus.Verified or PaymentStatus.Success => "verified",
            PaymentStatus.Rejected => "rejected",
            _ => ""
        };

        public static string TypeText(PaymentType type) => type switch
        {
            PaymentType.DP => "DP",
            PaymentType.Full => "Pelunasan / Penuh",
            PaymentType.Transportation => "Transportasi",
            PaymentType.CancelDP or PaymentType.CancelFull or PaymentType.CancelTransportation => "Pengembalian dana",
            PaymentType.NotPaid => "Belum bayar",
            _ => type.ToString()
        };

        public static string ActionText(string action) => action switch
        {
            AuditActions.PaymentVerified => "memverifikasi",
            AuditActions.PaymentRejected => "menolak",
            AuditActions.Login => "masuk",
            _ => action
        };
    }
}
