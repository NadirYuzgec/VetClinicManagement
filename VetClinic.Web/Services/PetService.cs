using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;

    public PetService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Pet>> GetAllAsync(string? ownerId = null)
    {
        var query = _db.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ownerId))
            query = query.Where(p => p.OwnerId == ownerId);

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<Pet?> GetByIdAsync(int id)
    {
        return await _db.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
                .ThenInclude(v => v.AdministeredByVet)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<ServiceResult<Pet>> CreateAsync(Pet pet)
    {
        if (pet.BirthDate.HasValue && pet.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult<Pet>.Fail("Doğum tarihi bugünden ileri bir tarih olamaz.");

        if (pet.WeightKg < 0.05m || pet.WeightKg > 250m)
            return ServiceResult<Pet>.Fail("Kilo 0.05 ile 250 kg arasında olmalıdır.");

        pet.Name = pet.Name.Trim();
        pet.Species = pet.Species.Trim();
        pet.Breed = pet.Breed?.Trim();
        pet.Notes = pet.Notes?.Trim();
        pet.CreatedAt = DateTime.UtcNow;

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<ServiceResult> UpdateAsync(Pet pet, string currentUserId, bool isAdmin)
    {
        var existing = await _db.Pets.FindAsync(pet.Id);
        if (existing is null)
            return ServiceResult.Fail("Evcil hayvan kaydı bulunamadı.");

        // IDOR Koruması: Sadece hayvanın sahibi veya Admin güncelleyebilir
        if (!isAdmin && existing.OwnerId != currentUserId)
            return ServiceResult.Forbidden();

        if (pet.BirthDate.HasValue && pet.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult.Fail("Doğum tarihi bugünden ileri bir tarih olamaz.");

        if (pet.WeightKg < 0.05m || pet.WeightKg > 250m)
            return ServiceResult.Fail("Kilo 0.05 ile 250 kg arasında olmalıdır.");

        existing.Name = pet.Name.Trim();
        existing.Species = pet.Species.Trim();
        existing.Breed = pet.Breed?.Trim();
        existing.BirthDate = pet.BirthDate;
        existing.WeightKg = pet.WeightKg;
        existing.Notes = pet.Notes?.Trim();

        if (!string.IsNullOrWhiteSpace(pet.PhotoUrl))
            existing.PhotoUrl = pet.PhotoUrl;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<string?>> DeleteAsync(int id, string currentUserId, bool isAdmin)
    {
        var existing = await _db.Pets.FindAsync(id);
        if (existing is null)
            return ServiceResult<string?>.Fail("Evcil hayvan kaydı bulunamadı.");

        // IDOR Koruması
        if (!isAdmin && existing.OwnerId != currentUserId)
            return ServiceResult<string?>.Forbidden();

        if (await _db.Appointments.AnyAsync(a => a.PetId == id))
            return ServiceResult<string?>.Fail("Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");

        var oldPhotoUrl = existing.PhotoUrl;
        _db.Pets.Remove(existing);
        await _db.SaveChangesAsync();

        return ServiceResult<string?>.Ok(oldPhotoUrl);
    }
}