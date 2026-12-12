using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class ServiceItemService : IServiceItemService
{
    private readonly ApplicationDbContext _db;

    public ServiceItemService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ServiceItem>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _db.ServiceItems
            .Include(s => s.Clinic)
            .AsNoTracking();

        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);

        if (onlyActive)
            query = query.Where(s => s.IsActive);

        return await query.OrderBy(s => s.Clinic.Name).ThenBy(s => s.Name).ToListAsync();
    }

    public async Task<ServiceItem?> GetByIdAsync(int id)
    {
        return await _db.ServiceItems
            .Include(s => s.Clinic)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<ServiceItem>> CreateAsync(ServiceItem item)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == item.ClinicId))
            return ServiceResult<ServiceItem>.Fail("Seçilen klinik bulunamadı.");

        if (item.DurationMinutes < 5 || item.DurationMinutes > 480)
            return ServiceResult<ServiceItem>.Fail("Hizmet süresi 5 ile 480 dakika arasında olmalıdır.");

        if (item.Price < 0)
            return ServiceResult<ServiceItem>.Fail("Hizmet ücreti negatif olamaz.");

        item.Name = item.Name.Trim();
        item.Description = item.Description?.Trim();

        _db.ServiceItems.Add(item);
        await _db.SaveChangesAsync();
        return ServiceResult<ServiceItem>.Ok(item);
    }

    public async Task<ServiceResult> UpdateAsync(ServiceItem item)
    {
        var existing = await _db.ServiceItems.FindAsync(item.Id);
        if (existing is null)
            return ServiceResult.Fail("Hizmet bulunamadı.");

        if (!await _db.Clinics.AnyAsync(c => c.Id == item.ClinicId))
            return ServiceResult.Fail("Seçilen klinik bulunamadı.");

        existing.ClinicId = item.ClinicId;
        existing.Name = item.Name.Trim();
        existing.Description = item.Description?.Trim();
        existing.DurationMinutes = item.DurationMinutes;
        existing.Price = item.Price;
        existing.IsActive = item.IsActive;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _db.ServiceItems.FindAsync(id);
        if (existing is null)
            return ServiceResult.Fail("Hizmet bulunamadı.");

        if (await _db.Appointments.AnyAsync(a => a.ServiceItemId == id))
            return ServiceResult.Fail("Bu hizmete ait randevu kayıtları bulunduğu için silinemez. Pasif duruma alabilirsiniz.");

        _db.ServiceItems.Remove(existing);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}