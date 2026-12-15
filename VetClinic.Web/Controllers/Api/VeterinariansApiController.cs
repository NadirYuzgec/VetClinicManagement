using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Services;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly IVeterinarianService _vetService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(
        IVeterinarianService vetService,
        IAppointmentService appointmentService)
    {
        _vetService = vetService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] int? clinicId = null,
        [FromQuery] string? specialty = null,
        [FromQuery] int? serviceItemId = null,
        [FromQuery] DateOnly? availableOn = null)
    {
        var vets = await _vetService.GetAllAsync(clinicId: clinicId, onlyActive: true);

        var filtered = vets.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(specialty))
            filtered = filtered.Where(v => v.Specialty.Contains(specialty.Trim(), StringComparison.OrdinalIgnoreCase));

        if (serviceItemId.HasValue)
            filtered = filtered.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceItemId == serviceItemId.Value));

        if (availableOn.HasValue)
        {
            var targetDay = availableOn.Value.DayOfWeek;
            filtered = filtered.Where(v => v.Availabilities.Any(a => a.IsAvailable && a.DayOfWeek == targetDay));
        }

        var result = filtered.Select(v => new VeterinarianDto(
            v.Id,
            v.ClinicId,
            v.Clinic.Name,
            v.FullName,
            v.Specialty,
            v.LicenseNumber,
            v.Bio,
            v.VeterinarianServices.Select(vs => vs.ServiceItem.Name).OrderBy(n => n).ToList(),
            v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new VetAvailabilityDto(a.DayOfWeek, a.StartTime, a.EndTime))
                .ToList())).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}/available-slots")]
    public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailableSlots(
        int id,
        [FromQuery] int serviceItemId,
        [FromQuery] DateOnly date)
    {
        if (serviceItemId <= 0)
            return BadRequest(new { error = "Geçerli bir serviceItemId belirtilmelidir." });

        var slots = await _appointmentService.GetAvailableSlotsAsync(id, serviceItemId, date);
        return Ok(slots);
    }
}