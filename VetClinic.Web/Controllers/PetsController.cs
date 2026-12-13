using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IWebHostEnvironment _env;

    public PetsController(
        IPetService petService,
        IVaccinationService vaccinationService,
        IWebHostEnvironment env)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);
    private bool IsVet => User.IsInRole(Roles.Veteriner);
    private bool IsStaff => IsAdmin || IsVet;

    public async Task<IActionResult> Index()
    {
        // Admin ve Veteriner tüm hastaları görür; Üye yalnızca kendi hayvanlarını görür
        var pets = IsStaff
            ? await _petService.GetAllAsync()
            : await _petService.GetAllAsync(CurrentUserId);

        return View(pets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
            return NotFound();

        // IDOR Koruması
        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        var vaccinations = await _vaccinationService.GetByPetIdAsync(id);

        return View(new PetDetailsViewModel
        {
            Pet = pet,
            Vaccinations = vaccinations,
            CanEditPet = IsAdmin || pet.OwnerId == CurrentUserId,
            CanManageVaccinations = IsStaff || pet.OwnerId == CurrentUserId
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var photoResult = await SavePhotoAsync(model.PhotoFile);
        if (!photoResult.Success)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoResult.ErrorMessage!);
            return View(model);
        }

        var result = await _petService.CreateAsync(new Pet
        {
            OwnerId = CurrentUserId,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            Notes = model.Notes,
            PhotoUrl = photoResult.Data
        });

        if (!result.Success)
        {
            DeletePhotoFile(photoResult.Data);
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = $"{result.Data!.Name} başarıyla eklendi.";
        return RedirectToAction(nameof(Details), new { id = result.Data.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
            return NotFound();

        // IDOR Koruması
        if (!IsAdmin && pet.OwnerId != CurrentUserId)
            return Forbid();

        return View(new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = pet.Notes,
            ExistingPhotoUrl = pet.PhotoUrl
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var existing = await _petService.GetByIdAsync(id);
        if (existing is null)
            return NotFound();

        if (!IsAdmin && existing.OwnerId != CurrentUserId)
            return Forbid();

        if (!ModelState.IsValid)
        {
            model.ExistingPhotoUrl = existing.PhotoUrl;
            return View(model);
        }

        string? newPhotoUrl = null;
        if (model.PhotoFile is not null)
        {
            var photoResult = await SavePhotoAsync(model.PhotoFile);
            if (!photoResult.Success)
            {
                model.ExistingPhotoUrl = existing.PhotoUrl;
                ModelState.AddModelError(nameof(model.PhotoFile), photoResult.ErrorMessage!);
                return View(model);
            }
            newPhotoUrl = photoResult.Data;
        }

        var result = await _petService.UpdateAsync(
            new Pet
            {
                Id = model.Id,
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                Notes = model.Notes,
                PhotoUrl = newPhotoUrl
            },
            CurrentUserId,
            IsAdmin);

        if (result.IsForbidden)
        {
            DeletePhotoFile(newPhotoUrl);
            return Forbid();
        }

        if (!result.Success)
        {
            DeletePhotoFile(newPhotoUrl);
            model.ExistingPhotoUrl = existing.PhotoUrl;
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        if (newPhotoUrl is not null && !string.IsNullOrWhiteSpace(existing.PhotoUrl))
            DeletePhotoFile(existing.PhotoUrl);

        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeleteAsync(id, CurrentUserId, IsAdmin);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        DeletePhotoFile(result.Data);
        TempData["Success"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ServiceResult<string?>> SavePhotoAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return ServiceResult<string?>.Ok(null);

        if (file.Length > MaxPhotoBytes)
            return ServiceResult<string?>.Fail("Fotoğraf boyutu en fazla 2 MB olabilir.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return ServiceResult<string?>.Fail("Yalnızca JPG, JPEG, PNG veya WEBP formatında fotoğraf yüklenebilir.");

        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<string?>.Fail("Geçersiz dosya içeriği.");

        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ServiceResult<string?>.Ok($"/uploads/pets/{fileName}");
    }

    private void DeletePhotoFile(string? photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl) || !photoUrl.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
            return;

        var relativePath = photoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_env.WebRootPath, relativePath);
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}