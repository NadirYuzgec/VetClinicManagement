using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ServicesController : Controller
{
    private readonly IServiceItemService _serviceItemService;
    private readonly IClinicService _clinicService;

    public ServicesController(IServiceItemService serviceItemService, IClinicService clinicService)
    {
        _serviceItemService = serviceItemService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _serviceItemService.GetAllAsync();
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ServiceItemFormViewModel();
        await PopulateClinicsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceItemFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(model);
            return View(model);
        }

        var result = await _serviceItemService.CreateAsync(new ServiceItem
        {
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateClinicsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _serviceItemService.GetByIdAsync(id);
        if (item is null)
            return NotFound();

        var model = new ServiceItemFormViewModel
        {
            Id = item.Id,
            ClinicId = item.ClinicId,
            Name = item.Name,
            Description = item.Description,
            DurationMinutes = item.DurationMinutes,
            Price = item.Price,
            IsActive = item.IsActive
        };

        await PopulateClinicsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceItemFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(model);
            return View(model);
        }

        var result = await _serviceItemService.UpdateAsync(new ServiceItem
        {
            Id = model.Id,
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        });

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateClinicsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceItemService.DeleteAsync(id);
        if (!result.Success)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Hizmet silindi.";

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsAsync(ServiceItemFormViewModel model)
    {
        var clinics = await _clinicService.GetAllAsync();
        model.Clinics = clinics
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == model.ClinicId))
            .ToList();
    }
}