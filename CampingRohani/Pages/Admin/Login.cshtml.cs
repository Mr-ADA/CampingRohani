using CampingRohani.Data;
using CampingRohani.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampingRohani.Pages.Admin
{
    public class LoginModel : PageModel
    {
        private const string GenericError = "Email atau kata sandi salah.";

        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly CampingRohaniContext _context;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(
            SignInManager<AppUser> signInManager,
            UserManager<AppUser> userManager,
            CampingRohaniContext context,
            ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _context = context;
            _logger = logger;
        }

        [BindProperty]
        public string Email { get; set; } = "";

        [BindProperty]
        public string Password { get; set; } = "";

        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        public string? ErrorMessage { get; private set; }

        public IActionResult OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return LocalRedirect(SafeReturnUrl());
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var email = (Email ?? "").Trim();
            if (email.Length == 0 || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Isi email dan kata sandi.";
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(email);

            // Same message for "no such account", "disabled" and "wrong password",
            // so the form can't be used to find out which emails have accounts.
            if (user is null || !user.IsActive)
            {
                ErrorMessage = GenericError;
                return Page();
            }

            var result = await _signInManager.PasswordSignInAsync(user, Password, isPersistent: false, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                _logger.LogWarning("Staff account {UserId} locked out after failed logins", user.Id);
                ErrorMessage = "Terlalu banyak percobaan gagal. Akun dikunci sementara, coba lagi dalam 15 menit.";
                return Page();
            }
            if (!result.Succeeded)
            {
                ErrorMessage = GenericError;
                return Page();
            }

            user.LastLoginTime = DateTime.Now;
            await _userManager.UpdateAsync(user);

            _context.AdminAuditLogs.Add(new AdminAuditLog
            {
                UserId = user.Id,
                UserName = string.IsNullOrWhiteSpace(user.FullName) ? email : user.FullName,
                Action = AuditActions.Login,
                EntityType = nameof(AppUser),
                EntityId = user.Id,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                CreatedTime = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return LocalRedirect(SafeReturnUrl());
        }

        // Only redirect back inside this site (prevents open redirects via ?ReturnUrl=https://evil...).
        private string SafeReturnUrl()
            => !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/admin";
    }
}
