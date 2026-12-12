using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync(bool onlyActive = false);
    Task<Clinic?> GetByIdAsync(int id);
    Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic);
    Task<ServiceResult> UpdateAsync(Clinic clinic);
    Task<ServiceResult> DeleteAsync(int id);
}