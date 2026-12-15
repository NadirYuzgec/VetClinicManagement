using System.ComponentModel.DataAnnotations;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Models.Dtos;

public record TokenRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record TokenResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string Email,
    string FullName,
    IList<string> Roles);

public record ClinicDto(
    int Id,
    string Name,
    string Address,
    string? Phone,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime,
    int ServiceCount,
    int VeterinarianCount);

public record ServiceItemDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price);

public record VetAvailabilityDto(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);

public record VeterinarianDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string FullName,
    string Specialty,
    string? LicenseNumber,
    string? Bio,
    List<string> Services,
    List<VetAvailabilityDto> Availabilities);

public record PetDto(
    int Id,
    string Name,
    string Species,
    string? Breed,
    DateOnly? BirthDate,
    decimal WeightKg,
    string? PhotoUrl,
    string OwnerName,
    int VaccinationCount);

public record VaccinationDto(
    int Id,
    int PetId,
    string PetName,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? AdministeredByVet,
    string? Notes);

public record AppointmentDto(
    int Id,
    int ClinicId,
    string ClinicName,
    int PetId,
    string PetName,
    string PetSpecies,
    string OwnerName,
    int VeterinarianId,
    string VeterinarianName,
    int ServiceItemId,
    string ServiceName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? RejectionReason);

public record CreateAppointmentApiRequest(
    [Required] int PetId,
    [Required] int VeterinarianId,
    [Required] int ServiceItemId,
    [Required] DateTime StartTime,
    [StringLength(500)] string? OwnerNotes);

public record AppointmentActionRequest(
    [StringLength(1500)] string? Note);

public record VetWorkloadDto(
    int VeterinarianId,
    string FullName,
    string ClinicName,
    int TotalAppointments,
    int CompletedAppointments);

public record ClinicStatsDto(
    int ActiveClinics,
    int ActiveVeterinarians,
    int TotalPets,
    int TotalAppointments,
    int PendingAppointments,
    int ApprovedAppointments,
    int CompletedAppointments,
    int CancelledOrRejectedAppointments,
    decimal CompletedRevenue,
    int UpcomingVaccinationsNext30Days,
    List<VetWorkloadDto> VeterinarianWorkloads);