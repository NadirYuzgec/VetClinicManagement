using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IVeterinarianService _vetService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceItemService serviceItemService,
        IVeterinarianService vetService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceItemService = serviceItemService;
        _vetService = vetService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);
    private bool IsVet => User.IsInRole(Roles.Veteriner);

    public async Task<IActionResult> Index(AppointmentStatus? status = null)
    {
        List<Appointment> appointments;
        string title;

        if (IsAdmin)
        {
            appointments = await _appointmentService.GetAllAsync(status);
            title = "Tüm Klinik Randevuları";
        }
        else if (IsVet)
        {
            var vetProfile = await _vetService.GetByUserIdAsync(CurrentUserId);
            if (vetProfile is null)
            {
                TempData["Error"] = "Hesabınıza tanımlı bir veteriner hekim profili bulunamadı.";
                return RedirectToAction("Index", "Home");
            }

            appointments = await _appointmentService.GetForVeterinarianAsync(vetProfile.Id, status);
            title = $"Randevularım ({vetProfile.FullName})";
        }
        else
        {
            appointments = await _appointmentService.GetForOwnerAsync(CurrentUserId, status);
            title = "Randevularım";
        }

        return View(new AppointmentIndexViewModel
        {
            Appointments = appointments,
            SelectedStatus = status,
            PageTitle = title,
            CanBook = !IsVet
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
            return NotFound();

        var isOwner = appointment.Pet.OwnerId == CurrentUserId;
        var isAssignedVet = appointment.Veterinarian.UserId == CurrentUserId;

        // IDOR Koruması
        if (!IsAdmin && !isOwner && !isAssignedVet)
            return Forbid();

        var isActiveStatus = appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Approved;

        return View(new AppointmentDetailsViewModel
        {
            Appointment = appointment,
            CanVetManage = (IsAdmin || isAssignedVet) && isActiveStatus,
            CanOwnerCancel = (IsAdmin || isOwner) && isActiveStatus
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null, int? serviceItemId = null, int? veterinarianId = null, DateOnly? date = null)
    {
        if (IsVet && !IsAdmin)
            return Forbid();

        var model = new AppointmentCreateViewModel
        {
            PetId = petId ?? 0,
            ServiceItemId = serviceItemId ?? 0,
            VeterinarianId = veterinarianId ?? 0,
            Date = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        await PopulateCreateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (IsVet && !IsAdmin)
            return Forbid();

        if (!ModelState.IsValid)
        {
            await PopulateCreateOptionsAsync(model);
            return View(model);
        }

        if (!DateTime.TryParseExact(
            model.SelectedStartTime,
            "yyyy-MM-ddTHH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedStart))
        {
            ModelState.AddModelError(nameof(model.SelectedStartTime), "Geçersiz saat dilimi seçimi.");
            await PopulateCreateOptionsAsync(model);
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(
            new CreateAppointmentRequest(
                model.PetId,
                model.VeterinarianId,
                model.ServiceItemId,
                parsedStart,
                model.OwnerNotes),
            CurrentUserId,
            IsAdmin);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateCreateOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Randevu talebiniz başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = result.Data!.Id });
    }

    // Dinamik slot yükleme (AJAX / Fetch için)
    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int veterinarianId, int serviceItemId, DateOnly date)
    {
        if (veterinarianId <= 0 || serviceItemId <= 0)
            return Json(Array.Empty<object>());

        var slots = await _appointmentService.GetAvailableSlotsAsync(veterinarianId, serviceItemId, date);
        return Json(slots.Select(s => new
        {
            value = s.StartTime.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture),
            label = s.Label
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAsync(id, CurrentUserId, IsAdmin);
        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Randevu onaylandı.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await _appointmentService.RejectAsync(id, rejectionReason, CurrentUserId, IsAdmin);
        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Randevu reddedildi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? examinationNotes)
    {
        var result = await _appointmentService.CompleteAsync(id, examinationNotes, CurrentUserId, IsAdmin);
        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Muayene tamamlandı ve notlar kaydedildi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? cancelReason)
    {
        var result = await _appointmentService.CancelByOwnerAsync(id, cancelReason, CurrentUserId, IsAdmin);
        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Randevu iptal edildi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateCreateOptionsAsync(AppointmentCreateViewModel model)
    {
        var pets = IsAdmin
            ? await _petService.GetAllAsync()
            : await _petService.GetAllAsync(CurrentUserId);

        if (model.PetId == 0 && pets.Count == 1)
            model.PetId = pets[0].Id;

        model.Pets = pets
            .Select(p => new SelectListItem(
                IsAdmin ? $"{p.Name} ({p.Species} — Sahip: {p.Owner.FullName})" : $"{p.Name} ({p.Species})",
                p.Id.ToString(),
                p.Id == model.PetId))
            .ToList();

        var services = await _serviceItemService.GetAllAsync(onlyActive: true);
        if (model.ServiceItemId == 0 && services.Any())
            model.ServiceItemId = services[0].Id;

        model.Services = services
            .Select(s => new SelectListItem(
                $"{s.Name} — {s.Clinic.Name} ({s.DurationMinutes} dk / {s.Price:N0} TL)",
                s.Id.ToString(),
                s.Id == model.ServiceItemId))
            .ToList();

        var vets = await _vetService.GetAllAsync(onlyActive: true);
        if (model.VeterinarianId == 0 && vets.Any())
        {
            var matchingVet = vets.FirstOrDefault(v => v.VeterinarianServices.Any(vs => vs.ServiceItemId == model.ServiceItemId));
            model.VeterinarianId = matchingVet?.Id ?? vets[0].Id;
        }

        model.Veterinarians = vets
            .Select(v => new SelectListItem(
                $"{v.FullName} — {v.Specialty} ({v.Clinic.Name})",
                v.Id.ToString(),
                v.Id == model.VeterinarianId))
            .ToList();

        if (model.VeterinarianId > 0 && model.ServiceItemId > 0)
        {
            model.AvailableSlots = await _appointmentService.GetAvailableSlotsAsync(
                model.VeterinarianId,
                model.ServiceItemId,
                model.Date);
        }
    }
}