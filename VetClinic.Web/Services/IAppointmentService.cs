using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public record AvailableSlotDto(DateTime StartTime, DateTime EndTime, string Label);

public record CreateAppointmentRequest(
    int PetId,
    int VeterinarianId,
    int ServiceItemId,
    DateTime StartTime,
    string? OwnerNotes);

public interface IAppointmentService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int veterinarianId, int serviceItemId, DateOnly date);
    Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null);
    Task<List<Appointment>> GetForOwnerAsync(string ownerId, AppointmentStatus? status = null);
    Task<List<Appointment>> GetForVeterinarianAsync(int veterinarianId, AppointmentStatus? status = null);
    Task<Appointment?> GetByIdAsync(int id);

    Task<ServiceResult<Appointment>> CreateAsync(CreateAppointmentRequest request, string currentUserId, bool isAdmin);
    Task<ServiceResult> ApproveAsync(int appointmentId, string currentUserId, bool isAdmin);
    Task<ServiceResult> RejectAsync(int appointmentId, string? reason, string currentUserId, bool isAdmin);
    Task<ServiceResult> CompleteAsync(int appointmentId, string? examinationNotes, string currentUserId, bool isAdmin);
    Task<ServiceResult> CancelByOwnerAsync(int appointmentId, string? reason, string currentUserId, bool isAdmin);
}