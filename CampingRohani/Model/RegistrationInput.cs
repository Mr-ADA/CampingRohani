using System.ComponentModel.DataAnnotations;
using CampingRohani.Helper;

namespace CampingRohani.Model
{
    /// <summary>
    /// What a visitor may fill in on the registration form. Separate from <see cref="Participant"/>
    /// so a crafted request can't set internal fields (IDs, transport section, timestamps).
    /// </summary>
    public class RegistrationInput
    {
        [Required(ErrorMessage = "Nama lengkap wajib diisi.")]
        [StringLength(200, ErrorMessage = "Nama lengkap maksimal 200 karakter.")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "Email wajib diisi.")]
        [EmailAddress(ErrorMessage = "Format email tidak valid.")]
        [StringLength(200, ErrorMessage = "Email maksimal 200 karakter.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Nomor WhatsApp wajib diisi.")]
        [StringLength(30, ErrorMessage = "Nomor WhatsApp terlalu panjang.")]
        [CustomValidation(typeof(RegistrationInput), nameof(ValidatePhone))]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Paroki / gereja wajib diisi.")]
        [StringLength(200, ErrorMessage = "Paroki / gereja maksimal 200 karakter.")]
        public string? Parish { get; set; }

        [Required(ErrorMessage = "Daerah domisili wajib dipilih.")]
        public int? RegionId { get; set; }

        [Required(ErrorMessage = "Usia wajib diisi.")]
        [Range(1, 120, ErrorMessage = "Usia harus antara 1 dan 120 tahun.")]
        public int? Age { get; set; }

        [StringLength(2000, ErrorMessage = "Catatan khusus maksimal 2000 karakter.")]
        public string? AdditionalDescription { get; set; }

        /// <summary>Name without extra spaces, so "Budi  Santoso " and "Budi Santoso" are the same person.</summary>
        public string CleanName => string.Join(' ', (Name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        // A field rule (not IValidatableObject), so it is reported together with the other field errors.
        public static ValidationResult? ValidatePhone(string? phone, ValidationContext context)
            => string.IsNullOrWhiteSpace(phone) || WhatsAppFormat.Number(phone).Length is >= 9 and <= 15
                ? ValidationResult.Success
                : new ValidationResult("Nomor WhatsApp tidak valid. Contoh: +62 812 3456 7890.", [context.MemberName!]);
    }
}
