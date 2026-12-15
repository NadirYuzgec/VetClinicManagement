using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Services;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt)]
public class PetsApiController : ControllerBase
{
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;

    public PetsApiController(IPetService petService, IVaccinationService vaccinationService)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsStaff => User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Veteriner);

    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetPets([FromQuery] string? species = null)
    {
        var pets = IsStaff
            ? await _petService.GetAllAsync()
            : await _petService.GetAllAsync(CurrentUserId);

        var filtered = pets.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(species))
            filtered = filtered.Where(p => p.Species.Equals(species.Trim(), StringComparison.OrdinalIgnoreCase));

        var result = filtered.Select(p => new PetDto(
            p.Id,
            p.Name,
            p.Species,
            p.Breed,
            p.BirthDate,
            p.WeightKg,
            p.PhotoUrl,
            p.Owner.FullName,
            p.Vaccinations.Count)).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<List<VaccinationDto>>> GetPetVaccinations(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
            return NotFound(new { error = "Evcil hayvan bulunamadı." });

        // IDOR Koruması
        if (!IsStaff && pet.OwnerId != CurrentUserId)
            return Forbid();

        var records = await _vaccinationService.GetByPetIdAsync(id);
        var result = records.Select(v => new VaccinationDto(
            v.Id,
            v.PetId,
            pet.Name,
            v.VaccineName,
            v.AdministeredDate,
            v.NextDueDate,
            v.AdministeredByVet?.FullName,
            v.Notes)).ToList();

        return Ok(result);
    }

    [HttpGet("vaccinations/upcoming")]
    public async Task<ActionResult<List<VaccinationDto>>> GetUpcomingVaccinations([FromQuery] int withinDays = 30)
    {
        if (withinDays is < 1 or > 365)
            return BadRequest(new { error = "withinDays 1 ile 365 arasında olmalıdır." });

        var records = IsStaff
            ? await _vaccinationService.GetUpcomingDueAsync(ownerId: null, withinDays: withinDays)
            : await _vaccinationService.GetUpcomingDueAsync(ownerId: CurrentUserId, withinDays: withinDays);

        var result = records.Select(v => new VaccinationDto(
            v.Id,
            v.PetId,
            v.Pet.Name,
            v.VaccineName,
            v.AdministeredDate,
            v.NextDueDate,
            v.AdministeredByVet?.FullName,
            v.Notes)).ToList();

        return Ok(result);
    }
}