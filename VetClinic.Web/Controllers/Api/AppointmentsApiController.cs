using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt)]
public class AppointmentsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IVeterinarianService _vetService;

    public AppointmentsApiController(
        IAppointmentService appointmentService,
        IVeterinarianService vetService)
    {
        _appointmentService = appointmentService;
        _vetService = vetService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(Roles.Admin);
    private bool IsVet => User.IsInRole(Roles.Veteriner);

    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAppointments(
        [FromQuery] AppointmentStatus? status = null,
        [FromQuery] DateOnly? date = null)
    {
        List<Appointment> appointments;

        if (IsAdmin)
        {
            appointments = await _appointmentService.GetAllAsync(status);
        }
        else if (IsVet)
        {
            var vetProfile = await _vetService.GetByUserIdAsync(CurrentUserId);
            if (vetProfile is null)
                return Ok(new List<AppointmentDto>());

            appointments = await _appointmentService.GetForVeterinarianAsync(vetProfile.Id, status);
        }
        else
        {
            appointments = await _appointmentService.GetForOwnerAsync(CurrentUserId, status);
        }

        var filtered = appointments.AsEnumerable();
        if (date.HasValue)
            filtered = filtered.Where(a => DateOnly.FromDateTime(a.StartTime) == date.Value);

        return Ok(filtered.Select(MapToDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
            return NotFound(new { error = "Randevu bulunamadı." });

        var isOwner = appointment.Pet.OwnerId == CurrentUserId;
        var isAssignedVet = appointment.Veterinarian.UserId == CurrentUserId;

        if (!IsAdmin && !isOwner && !isAssignedVet)
            return Forbid();

        return Ok(MapToDto(appointment));
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentApiRequest request)
    {
        if (IsVet && !IsAdmin)
            return Forbid();

        var result = await _appointmentService.CreateAsync(
            new CreateAppointmentRequest(
                request.PetId,
                request.VeterinarianId,
                request.ServiceItemId,
                request.StartTime,
                request.OwnerNotes),
            CurrentUserId,
            IsAdmin);

        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            return Conflict(new { error = result.ErrorMessage });

        var created = await _appointmentService.GetByIdAsync(result.Data!.Id);
        return CreatedAtAction(nameof(GetById), new { id = created!.Id }, MapToDto(created));
    }

    [HttpPatch("{id:int}/approve")]
    [Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt, Roles = Roles.Admin + "," + Roles.Veteriner)]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAsync(id, CurrentUserId, IsAdmin);
        return ToActionResult(result, "Randevu onaylandı.");
    }

    [HttpPatch("{id:int}/reject")]
    [Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt, Roles = Roles.Admin + "," + Roles.Veteriner)]
    public async Task<IActionResult> Reject(int id, [FromBody] AppointmentActionRequest? body = null)
    {
        var result = await _appointmentService.RejectAsync(id, body?.Note, CurrentUserId, IsAdmin);
        return ToActionResult(result, "Randevu reddedildi.");
    }

    [HttpPatch("{id:int}/complete")]
    [Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt, Roles = Roles.Admin + "," + Roles.Veteriner)]
    public async Task<IActionResult> Complete(int id, [FromBody] AppointmentActionRequest? body = null)
    {
        var result = await _appointmentService.CompleteAsync(id, body?.Note, CurrentUserId, IsAdmin);
        return ToActionResult(result, "Muayene tamamlandı.");
    }

    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, [FromBody] AppointmentActionRequest? body = null)
    {
        var result = await _appointmentService.CancelByOwnerAsync(id, body?.Note, CurrentUserId, IsAdmin);
        return ToActionResult(result, "Randevu iptal edildi.");
    }

    private IActionResult ToActionResult(ServiceResult result, string message)
    {
        if (result.IsForbidden)
            return Forbid();

        if (!result.Success)
            return BadRequest(new { error = result.ErrorMessage });

        return Ok(new { message });
    }

    private static AppointmentDto MapToDto(Appointment a) => new(
        a.Id,
        a.ClinicId,
        a.Clinic.Name,
        a.PetId,
        a.Pet.Name,
        a.Pet.Species,
        a.Pet.Owner.FullName,
        a.VeterinarianId,
        a.Veterinarian.FullName,
        a.ServiceItemId,
        a.ServiceItem.Name,
        a.StartTime,
        a.EndTime,
        a.DurationMinutes,
        a.Price,
        a.Status,
        a.OwnerNotes,
        a.ExaminationNotes,
        a.RejectionReason);
}