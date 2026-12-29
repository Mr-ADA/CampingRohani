using CampingRohani.Helper;
using CampingRohani.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampingRohani.Pages.Admin
{
    // Server logs contain stack traces and personal data: committee admins only (TODO #3).
    // The /Admin folder convention in Program.cs enforces the same policy.
    [Authorize(Policy = AppPolicies.Admin)]
    public class LogsModel : PageModel
    {
        public List<string> AvailableLogs { get; set; } = new();
        public string SelectedLogContent { get; set; } = "";
        public string SelectedLogFile { get; set; } = "";

        public void OnGet(string? selectedLog = null)
        {
            AvailableLogs = ClsHelper.GetLogFiles();

            if (!string.IsNullOrEmpty(selectedLog))
            {
                SelectedLogFile = selectedLog;
                SelectedLogContent = ClsHelper.ReadLogFile(selectedLog) ?? "Log file not found";
            }
        }
    }
}