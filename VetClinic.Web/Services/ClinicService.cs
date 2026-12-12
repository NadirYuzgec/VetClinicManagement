using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _db;

    public ClinicService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Clinic>> GetAllAsync(bool onlyActive = false)
    {
        var query = _db.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .AsNoTracking();

        if (onlyActive)
            query = query.Where(c => c.IsActive);

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<Clinic?> GetByIdAsync(int id)
    {
        return await _db.Clinics
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return ServiceResult<Clinic>.Fail("Kapanış saati, açılış saatinden sonra olmalıdır.");

        clinic.Name = clinic.Name.Trim();
        clinic.Address = clinic.Address.Trim();
        clinic.Phone = clinic.Phone?.Trim();

        _db.Clinics.Add(clinic);
        await _db.SaveChangesAsync();
        return ServiceResult<Clinic>.Ok(clinic);
    }

    public async Task<ServiceResult> UpdateAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            return ServiceResult.Fail("Kapanış saati, açılış saatinden sonra olmalıdır.");

        var existing = await _db.Clinics.FindAsync(clinic.Id);
        if (existing is null)
            return ServiceResult.Fail("Klinik bulunamadı.");

        existing.Name = clinic.Name.Trim();
        existing.Address = clinic.Address.Trim();
        existing.Phone = clinic.Phone?.Trim();
        existing.OpeningTime = clinic.OpeningTime;
        existing.ClosingTime = clinic.ClosingTime;
        existing.IsActive = clinic.IsActive;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _db.Clinics.FindAsync(id);
        if (existing is null)
            return ServiceResult.Fail("Klinik bulunamadı.");

        var hasDependencies = await _db.ServiceItems.AnyAsync(s => s.ClinicId == id)
            || await _db.Veterinarians.AnyAsync(v => v.ClinicId == id)
            || await _db.Appointments.AnyAsync(a => a.ClinicId == id);

        if (hasDependencies)
            return ServiceResult.Fail("Bu kliniğe bağlı hizmet, veteriner veya randevu bulunduğu için silinemez. Bunun yerine pasif duruma alabilirsiniz.");

        _db.Clinics.Remove(existing);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}