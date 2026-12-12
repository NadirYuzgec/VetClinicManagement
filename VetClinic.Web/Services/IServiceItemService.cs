using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public interface IServiceItemService
{
    Task<List<ServiceItem>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<ServiceItem?> GetByIdAsync(int id);
    Task<ServiceResult<ServiceItem>> CreateAsync(ServiceItem item);
    Task<ServiceResult> UpdateAsync(ServiceItem item);
    Task<ServiceResult> DeleteAsync(int id);
}