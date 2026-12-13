using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<VaccinationRecord>> GetByPetIdAsync(int petId)
    {
        return await _db.VaccinationRecords
            .Include(v => v.AdministeredByVet)
            .AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();
    }

    public async Task<VaccinationRecord?> GetByIdAsync(int id)
    {
        return await _db.VaccinationRecords
            .Include(v => v.Pet)
            .Include(v => v.AdministeredByVet)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<List<VaccinationRecord>> GetUpcomingDueAsync(string? ownerId = null, int withinDays = 30)
    {
        var cutoff = DateOnly.FromDateTime(DateTime.Today.AddDays(withinDays));

        var query = _db.VaccinationRecords
            .Include(v => v.Pet)
            .Include(v => v.AdministeredByVet)
            .AsNoTracking()
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value <= cutoff);

        if (!string.IsNullOrWhiteSpace(ownerId))
            query = query.Where(v => v.Pet.OwnerId == ownerId);

        return await query
            .OrderBy(v => v.NextDueDate)
            .ToListAsync();
    }

    public async Task<ServiceResult<VaccinationRecord>> CreateAsync(VaccinationRecord record, string currentUserId, bool isStaff)
    {
        var pet = await _db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == record.PetId);
        if (pet is null)
            return ServiceResult<VaccinationRecord>.Fail("Evcil hayvan bulunamadı.");

        // IDOR Koruması: Yalnızca hayvan sahibi veya yetkili personel (Admin/Veteriner)
        if (!isStaff && pet.OwnerId != currentUserId)
            return ServiceResult<VaccinationRecord>.Forbidden();

        if (record.NextDueDate.HasValue && record.NextDueDate.Value <= record.AdministeredDate)
            return ServiceResult<VaccinationRecord>.Fail("Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");

        if (record.AdministeredByVetId.HasValue && !await _db.Veterinarians.AnyAsync(v => v.Id == record.AdministeredByVetId.Value))
            return ServiceResult<VaccinationRecord>.Fail("Seçilen veteriner hekim bulunamadı.");

        record.VaccineName = record.VaccineName.Trim();
        record.Notes = record.Notes?.Trim();

        _db.VaccinationRecords.Add(record);
        await _db.SaveChangesAsync();
        return ServiceResult<VaccinationRecord>.Ok(record);
    }

    public async Task<ServiceResult> UpdateAsync(VaccinationRecord record, string currentUserId, bool isStaff)
    {
        var existing = await _db.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == record.Id);

        if (existing is null)
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        if (!isStaff && existing.Pet.OwnerId != currentUserId)
            return ServiceResult.Forbidden();

        if (record.NextDueDate.HasValue && record.NextDueDate.Value <= record.AdministeredDate)
            return ServiceResult.Fail("Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");

        if (record.AdministeredByVetId.HasValue && !await _db.Veterinarians.AnyAsync(v => v.Id == record.AdministeredByVetId.Value))
            return ServiceResult.Fail("Seçilen veteriner hekim bulunamadı.");

        existing.VaccineName = record.VaccineName.Trim();
        existing.AdministeredDate = record.AdministeredDate;
        existing.NextDueDate = record.NextDueDate;
        existing.AdministeredByVetId = record.AdministeredByVetId;
        existing.Notes = record.Notes?.Trim();

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, string currentUserId, bool isStaff)
    {
        var existing = await _db.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (existing is null)
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        if (!isStaff && existing.Pet.OwnerId != currentUserId)
            return ServiceResult.Forbidden();

        _db.VaccinationRecords.Remove(existing);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}