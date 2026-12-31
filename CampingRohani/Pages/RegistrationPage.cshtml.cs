using CampingRohani.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using Microsoft.EntityFrameworkCore;
using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Services;

namespace CampingRohani.Pages
{
    public class RegistrationPageModel : PageModel
    {

        private readonly CampingRohaniContext _context;
        private readonly ClsCommon _common;
        private readonly ICounterService _counterService;
        private readonly IRegistrationAccess _access;

        public RegistrationPageModel(CampingRohaniContext context, ClsCommon common, ICounterService counterService, IRegistrationAccess access)
        {
            _context = context;
            _common = common;
            _counterService = counterService;
            _access = access;
        }

        [BindProperty]
        public Participant Participant { get; set; }

        [BindProperty]
        public Registration Registration { get; set; }

        [BindProperty(SupportsGet = true)]
        public int CampId { get; set; }
        public Camp? SelectedCamp { get; private set; }
        // List of regions for dropdown
        public List<Region> AvailableRegions { get; private set; } = new();
        // List of all camps for dropdown
        public List<Camp> AvailableCamps { get; private set; } = new();

        public async Task OnGetAsync()
        {
            ViewData["ThinFooter"] = true;

            /*
                Initial on get method, load the camp details and available regions for the selected camp.
             */
            try
            {

                // Load all available camps for dropdown
                AvailableCamps = await _context.Camps
                    .AsNoTracking()
                    .OrderBy(c => c.StartDate)
                    .ToListAsync();

                if (CampId > 0)
                {
                    SelectedCamp = await _context.Camps
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c => c.CampId == CampId);

                    if (SelectedCamp != null)
                    {
                        // Load regions belonging to the selected camp
                        AvailableRegions = await _context.Regions
                            .AsNoTracking()
                            .Where(r => r.CampId == CampId)
                            .OrderBy(r => r.RegionName)
                            .ToListAsync();

                        ClsHelper.LogInfo($"Registration page loaded for CampId: {CampId} with {AvailableRegions.Count} regions");
                    }
                    else
                    {
                        ClsHelper.LogWarning($"Camp with ID {CampId} not found");
                    }
                }
                else
                {
                    var firstCamp = AvailableCamps.FirstOrDefault();
                    if (firstCamp != null)
                    {
                        CampId = firstCamp.CampId;
                        SelectedCamp = firstCamp;

                        AvailableRegions = await _context.Regions
                            .AsNoTracking()
                            .Where(r => r.CampId == firstCamp.CampId)
                            .OrderBy(r => r.RegionName)
                            .ToListAsync();
                    }
                }

                ClsHelper.LogInfo($"Registration page loaded with {AvailableRegions.Count} regions available");
            }
            catch(Exception ex)
            {
                ClsHelper.LogError(ex, "Error loading registration page data");
                throw;
            } 
        }


        public async Task<IActionResult> OnPostAsync()
        {
            ViewData["ThinFooter"] = true;

            try
            {
                // =============================== Validate Camp ===============================
                // Validate camp exists
                var camp = await _context.Camps
                    .FirstOrDefaultAsync(c => c.CampId == CampId);

                if (camp == null)
                {
                    ModelState.AddModelError("", "Jenis camping yang dipilih tidak valid.");

                    AvailableCamps = await _context.Camps
                        .AsNoTracking()
                        .OrderBy(c => c.StartDate)
                        .ToListAsync();
                    return Page();
                }

                SelectedCamp = camp;

                // =============================== Validate Region ===============================
                // Validate region exists and belongs to the camp
                var region = await _context.Regions
                    .FirstOrDefaultAsync(r => r.RegionId == Participant.RegionId && r.CampId == CampId);

                if (region == null)
                {
                    ModelState.AddModelError(nameof(Participant.RegionId), "Wilayah yang dipilih tidak valid.");
                    
                    AvailableCamps = await _context.Camps
                       .AsNoTracking()
                       .OrderBy(c => c.StartDate)
                       .ToListAsync();

                    AvailableRegions = await _context.Regions
                        .AsNoTracking()
                        .Where(r => r.CampId == CampId)
                        .OrderBy(r => r.RegionName)
                        .ToListAsync();
                    return Page();
                }

                // =============================== Generate IDs + contact person (one atomic transaction) ===============================
                int contactPersonId = _common.AssignContactPerson(region.RegionId);

                await using var transaction = await _context.Database.BeginTransactionAsync();

                var (registrationId, _) = await _counterService.NextRegistrationAsync(CampId, camp.CampCode);
                var (participantId, participantRunning) = await _counterService.NextParticipantAsync(DateTime.Now.Year);
                var (paymentId, paymentRunning) = await _counterService.NextPaymentAsync(CampId);

                // =============================== Participant ===============================
                var registeredParticipant = new Participant
                {
                    ParticipantId = participantId,
                    IdNum = participantRunning,
                    RegionId = region.RegionId,
                    Name = Participant.Name,
                    Phone = Participant.Phone,
                    Email = Participant.Email,
                    Parish = Participant.Parish,
                    Age = Participant.Age,
                    // The note is optional: an empty field binds as null, but the column is NOT NULL.
                    AdditionalDescription = Participant.AdditionalDescription?.Trim() ?? "",
                    CreatedTime = DateTime.Now,
                    UpdatedTime = DateTime.Now
                };

                _context.Participants.Add(registeredParticipant);

                // =============================== Payment (NotPaid placeholder) ===============================
                Payment payment = new Payment
                {
                    PaymentId = paymentId,
                    RegistrationId = registrationId,
                    IdNum = paymentRunning,
                    Amount = 0,
                    PaymentTime = DateTime.Now,
                    PaymentType = PaymentType.NotPaid,
                    Status = PaymentStatus.Pending,
                    CreatedTime = DateTime.Now,
                    UpdatedTime = DateTime.Now
                };

                // =============================== RegistrationContactPerson ===============================
                List<RegistrationContactPerson> contactPersonAssignments = new List<RegistrationContactPerson>();
                RegistrationContactPerson registrationContactPerson = new RegistrationContactPerson
                {
                    RegistrationId = registrationId,
                    ContactPersonId = contactPersonId,
                    AssignedDate = DateTime.Now,
                    IsPrimary = true,
                    Notes = ""
                };
                contactPersonAssignments.Add(registrationContactPerson);

                // =============================== Registration ===============================
                //Masalah ketika CP ada 2, tidak bisa pakai one to one, one registration can have many CP
                var registration = new Registration
                {
                    RegistrationId = registrationId,
                    ParticipantId = registeredParticipant.ParticipantId,
                    Participant = registeredParticipant,
                    Payments = new List<Payment> { payment },
                    CampId = CampId,
                    Camp = camp,
                    ContactPersonAssignments = contactPersonAssignments,
                    RegistrationTime = DateTime.Now,
                    CreatedTime = DateTime.Now,
                    UpdatedTime = DateTime.Now
                };

                _context.Registrations.Add(registration);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                ClsHelper.LogInfo($"Registration successful: {registrationId} for participant: {participantId}");

                // This browser just registered, so it may open the payment page.
                _access.Grant(registrationId);
                return RedirectToPage("PaymentPage", new { registrationId = registrationId });
            }
            catch(Exception ex)
            {
                ClsHelper.LogError(ex, "Error processing registration");
                AvailableCamps = await _context.Camps
                    .AsNoTracking()
                    .OrderBy(c => c.StartDate)
                    .ToListAsync();
                AvailableRegions = await _context.Regions
                    .AsNoTracking()
                    .Where(r => r.CampId == CampId)
                    .OrderBy(r => r.RegionName)
                    .ToListAsync();
                return Page();
            }
        }
    }
}
