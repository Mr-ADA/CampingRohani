using CampingRohani.Helper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampingRohani.Pages.Admin
{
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