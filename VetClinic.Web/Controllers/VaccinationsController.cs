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
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVeterinarianService _vetService;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        IVeterinarianService vetService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _vetService = vetService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetByIdAsync(petId);
        if (pet is null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        int? defaultVetId = null;
        if (User.IsInRole(Roles.Veteriner))
        {
            var vetProfile = await _vetService.GetByUserIdAsync(CurrentUserId);
            defaultVetId = vetProfile?.Id;
        }

        var model = new VaccinationFormViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name,
            AdministeredByVetId = defaultVetId
        };

        await PopulateVetsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        var pet = await _petService.GetByIdAsync(model.PetId);
        if (pet is null)
            return NotFound();

        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        model.PetName = pet.Name;

        if (!ModelState.IsValid)
        {
            await PopulateVetsAsync(model);
            return View(model);
        }

        var result = await _vaccinationService.CreateAsync(
            new VaccinationRecord
            {
                PetId = model.PetId,
                VaccineName = model.VaccineName,
                AdministeredDate = model.AdministeredDate,
                NextDueDate = model.NextDueDate,
                AdministeredByVetId = model.AdministeredByVetId,
                Notes = model.Notes
            },
            CurrentUserId,
            IsStaff);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateVetsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccinationService.GetByIdAsync(id);
        if (record is null)
            return NotFound();

        if (!IsStaff && record.Pet.OwnerId != CurrentUserId)
            return Forbid();

        var model = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            PetName = record.Pet.Name,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            AdministeredByVetId = record.AdministeredByVetId,
            Notes = record.Notes
        };

        await PopulateVetsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var existing = await _vaccinationService.GetByIdAsync(id);
        if (existing is null)
            return NotFound();

        if (!IsStaff && existing.Pet.OwnerId != CurrentUserId)
            return Forbid();

        model.PetId = existing.PetId;
        model.PetName = existing.Pet.Name;

        if (!ModelState.IsValid)
        {
            await PopulateVetsAsync(model);
            return View(model);
        }

        var result = await _vaccinationService.UpdateAsync(
            new VaccinationRecord
            {
                Id = model.Id,
                PetId = existing.PetId,
                VaccineName = model.VaccineName,
                AdministeredDate = model.AdministeredDate,
                NextDueDate = model.NextDueDate,
                AdministeredByVetId = model.AdministeredByVetId,
                Notes = model.Notes
            },
            CurrentUserId,
            IsStaff);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateVetsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = existing.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int petId)
    {
        var result = await _vaccinationService.DeleteAsync(id, CurrentUserId, IsStaff);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Aşı kaydı silindi.";

        return RedirectToAction("Details", "Pets", new { id = petId });
    }

    private async Task PopulateVetsAsync(VaccinationFormViewModel model)
    {
        var vets = await _vetService.GetAllAsync(onlyActive: true);
        model.Veterinarians = vets
            .Select(v => new SelectListItem($"{v.FullName} ({v.Clinic.Name})", v.Id.ToString(), v.Id == model.AdministeredByVetId))
            .ToList();
    }
}