using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public interface IVaccinationService
{
    Task<List<VaccinationRecord>> GetByPetIdAsync(int petId);
    Task<VaccinationRecord?> GetByIdAsync(int id);
    Task<List<VaccinationRecord>> GetUpcomingDueAsync(string? ownerId = null, int withinDays = 30);
    Task<ServiceResult<VaccinationRecord>> CreateAsync(VaccinationRecord record, string currentUserId, bool isStaff);
    Task<ServiceResult> UpdateAsync(VaccinationRecord record, string currentUserId, bool isStaff);
    Task<ServiceResult> DeleteAsync(int id, string currentUserId, bool isStaff);
}