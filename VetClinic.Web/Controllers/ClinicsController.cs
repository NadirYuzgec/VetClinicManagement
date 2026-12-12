using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _clinicService.CreateAsync(new Clinic
        {
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            OpeningTime = model.OpeningTime,
            ClosingTime = model.ClosingTime,
            IsActive = model.IsActive
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
            return NotFound();

        return View(new ClinicFormViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            OpeningTime = clinic.OpeningTime,
            ClosingTime = clinic.ClosingTime,
            IsActive = clinic.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var result = await _clinicService.UpdateAsync(new Clinic
        {
            Id = model.Id,
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            OpeningTime = model.OpeningTime,
            ClosingTime = model.ClosingTime,
            IsActive = model.IsActive
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Klinik silindi.";

        return RedirectToAction(nameof(Index));
    }
}