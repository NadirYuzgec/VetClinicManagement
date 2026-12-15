using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Services;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("api/clinics")]
public class ClinicsApiController : ControllerBase
{
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IReportService _reportService;

    public ClinicsApiController(
        IClinicService clinicService,
        IServiceItemService serviceItemService,
        IReportService reportService)
    {
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ClinicDto>>> GetClinics()
    {
        var clinics = await _clinicService.GetAllAsync(onlyActive: true);
        var result = clinics.Select(c => new ClinicDto(
            c.Id,
            c.Name,
            c.Address,
            c.Phone,
            c.OpeningTime,
            c.ClosingTime,
            c.Services.Count(s => s.IsActive),
            c.Veterinarians.Count(v => v.IsActive))).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}/services")]
    public async Task<ActionResult<List<ServiceItemDto>>> GetClinicServices(
        int id,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] int? maxDurationMinutes = null)
    {
        var items = await _serviceItemService.GetAllAsync(clinicId: id, onlyActive: true);

        var filtered = items.AsEnumerable();
        if (maxPrice.HasValue)
            filtered = filtered.Where(s => s.Price <= maxPrice.Value);
        if (maxDurationMinutes.HasValue)
            filtered = filtered.Where(s => s.DurationMinutes <= maxDurationMinutes.Value);

        var result = filtered.Select(s => new ServiceItemDto(
            s.Id,
            s.ClinicId,
            s.Clinic.Name,
            s.Name,
            s.Description,
            s.DurationMinutes,
            s.Price)).ToList();

        return Ok(result);
    }

    [HttpGet("stats")]
    [Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt, Roles = Roles.Admin)]
    public async Task<ActionResult<ClinicStatsDto>> GetStats()
    {
        var stats = await _reportService.GetDashboardStatsAsync();
        return Ok(stats);
    }
}