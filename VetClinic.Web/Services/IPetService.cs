using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public interface IPetService
{
    Task<List<Pet>> GetAllAsync(string? ownerId = null);
    Task<Pet?> GetByIdAsync(int id);
    Task<ServiceResult<Pet>> CreateAsync(Pet pet);
    Task<ServiceResult> UpdateAsync(Pet pet, string currentUserId, bool isAdmin);
    Task<ServiceResult<string?>> DeleteAsync(int id, string currentUserId, bool isAdmin);
}