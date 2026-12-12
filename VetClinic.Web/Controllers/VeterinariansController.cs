using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vetService;
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;

    public VeterinariansController(
        IVeterinarianService vetService,
        IClinicService clinicService,
        IServiceItemService serviceItemService)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _vetService.GetAllAsync();
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.CreateAsync(
            new Veterinarian
            {
                ClinicId = model.ClinicId,
                FullName = model.FullName,
                Specialty = model.Specialty,
                LicenseNumber = model.LicenseNumber,
                Bio = model.Bio,
                IsActive = model.IsActive
            },
            model.SelectedServiceIds,
            model.AccountEmail,
            model.AccountPassword);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            FullName = vet.FullName,
            Specialty = vet.Specialty,
            LicenseNumber = vet.LicenseNumber,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceItemId).ToList()
        };

        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(
            new Veterinarian
            {
                Id = model.Id,
                ClinicId = model.ClinicId,
                FullName = model.FullName,
                Specialty = model.Specialty,
                LicenseNumber = model.LicenseNumber,
                Bio = model.Bio,
                IsActive = model.IsActive
            },
            model.SelectedServiceIds);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Veteriner hekim silindi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availabilities(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        var model = new VetAvailabilityPageViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.FullName,
            ClinicName = vet.Clinic.Name,
            ClinicOpeningTime = vet.Clinic.OpeningTime,
            ClinicClosingTime = vet.Clinic.ClosingTime,
            Availabilities = await _vetService.GetAvailabilitiesAsync(vet.Id),
            StartTime = vet.Clinic.OpeningTime,
            EndTime = vet.Clinic.ClosingTime
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(VetAvailabilityPageViewModel model)
    {
        var result = await _vetService.AddAvailabilityAsync(new VetAvailability
        {
            VeterinarianId = model.VeterinarianId,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            IsAvailable = true
        });

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Müsaitlik aralığı eklendi.";

        return RedirectToAction(nameof(Availabilities), new { id = model.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id, int veterinarianId)
    {
        var result = await _vetService.DeleteAvailabilityAsync(id);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Müsaitlik aralığı silindi.";

        return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
    }

    private async Task PopulateOptionsAsync(VeterinarianFormViewModel model)
    {
        var clinics = await _clinicService.GetAllAsync();
        model.Clinics = clinics
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == model.ClinicId))
            .ToList();

        var services = await _serviceItemService.GetAllAsync();
        model.AvailableServices = services
            .Select(s => new ServiceCheckboxItem
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                Label = $"{s.Name} ({s.Clinic.Name} — {s.DurationMinutes} dk / {s.Price:N0} TL)",
                IsSelected = model.SelectedServiceIds.Contains(s.Id)
            })
            .ToList();
    }
}