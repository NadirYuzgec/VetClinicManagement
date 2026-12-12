using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<Veterinarian?> GetByUserIdAsync(string userId);
    Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian vet,
        IEnumerable<int> serviceItemIds,
        string? accountEmail = null,
        string? accountPassword = null);
    Task<ServiceResult> UpdateAsync(Veterinarian vet, IEnumerable<int> serviceItemIds);
    Task<ServiceResult> DeleteAsync(int id);

    Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability);
    Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId);
}