using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false)
    {
        var query = _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ServiceItem)
            .Include(v => v.Availabilities)
            .AsNoTracking();

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);

        if (onlyActive)
            query = query.Where(v => v.IsActive);

        return await query.OrderBy(v => v.FullName).ToListAsync();
    }

    public async Task<Veterinarian?> GetByIdAsync(int id)
    {
        return await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ServiceItem)
            .Include(v => v.Availabilities)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Veterinarian?> GetByUserIdAsync(string userId)
    {
        return await _db.Veterinarians
            .Include(v => v.Clinic)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian vet,
        IEnumerable<int> serviceItemIds,
        string? accountEmail = null,
        string? accountPassword = null)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == vet.ClinicId))
            return ServiceResult<Veterinarian>.Fail("Seçilen klinik bulunamadı.");

        var hasEmail = !string.IsNullOrWhiteSpace(accountEmail);
        var hasPassword = !string.IsNullOrWhiteSpace(accountPassword);

        if (hasEmail != hasPassword)
            return ServiceResult<Veterinarian>.Fail("Hekim giriş hesabı oluşturmak için hem e-posta hem şifre birlikte girilmelidir.");

        if (hasEmail && hasPassword)
        {
            var normalizedEmail = accountEmail!.Trim();
            if (await _userManager.FindByEmailAsync(normalizedEmail) is not null)
                return ServiceResult<Veterinarian>.Fail("Bu e-posta adresi sistemde zaten kayıtlı.");

            var user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = vet.FullName.Trim(),
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, accountPassword!);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
                return ServiceResult<Veterinarian>.Fail($"Kullanıcı hesabı oluşturulamadı: {errors}");
            }

            await _userManager.AddToRoleAsync(user, Roles.Veteriner);
            vet.UserId = user.Id;
        }

        vet.FullName = vet.FullName.Trim();
        vet.Specialty = vet.Specialty.Trim();
        vet.LicenseNumber = vet.LicenseNumber?.Trim();
        vet.Bio = vet.Bio?.Trim();

        var validServiceIds = await _db.ServiceItems
            .Where(s => s.ClinicId == vet.ClinicId && serviceItemIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var serviceId in validServiceIds)
        {
            vet.VeterinarianServices.Add(new VetClinic.Web.Models.Entities.VeterinarianService
            {
                ServiceItemId = serviceId
            });
        }

        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();

        return ServiceResult<Veterinarian>.Ok(vet);
    }

    public async Task<ServiceResult> UpdateAsync(Veterinarian vet, IEnumerable<int> serviceItemIds)
    {
        var existing = await _db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == vet.Id);

        if (existing is null)
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");

        if (!await _db.Clinics.AnyAsync(c => c.Id == vet.ClinicId))
            return ServiceResult.Fail("Seçilen klinik bulunamadı.");

        existing.ClinicId = vet.ClinicId;
        existing.FullName = vet.FullName.Trim();
        existing.Specialty = vet.Specialty.Trim();
        existing.LicenseNumber = vet.LicenseNumber?.Trim();
        existing.Bio = vet.Bio?.Trim();
        existing.IsActive = vet.IsActive;

        var requestedIds = serviceItemIds.Distinct().ToHashSet();
        var validIds = await _db.ServiceItems
            .Where(s => s.ClinicId == vet.ClinicId && requestedIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        existing.VeterinarianServices.Clear();
        foreach (var serviceId in validIds)
        {
            existing.VeterinarianServices.Add(new VetClinic.Web.Models.Entities.VeterinarianService
            {
                VeterinarianId = existing.Id,
                ServiceItemId = serviceId
            });
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var existing = await _db.Veterinarians.FindAsync(id);
        if (existing is null)
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");

        if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
            return ServiceResult.Fail("Bu hekime ait randevu kayıtları bulunduğu için silinemez. Pasif duruma alabilirsiniz.");

        _db.Veterinarians.Remove(existing);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId)
    {
        var items = await _db.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        return items
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToList();
    }

    public async Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability)
    {
        if (availability.EndTime <= availability.StartTime)
            return ServiceResult<VetAvailability>.Fail("Bitiş saati, başlangıç saatinden sonra olmalıdır.");

        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == availability.VeterinarianId);

        if (vet is null)
            return ServiceResult<VetAvailability>.Fail("Veteriner hekim bulunamadı.");

        if (availability.StartTime < vet.Clinic.OpeningTime || availability.EndTime > vet.Clinic.ClosingTime)
        {
            return ServiceResult<VetAvailability>.Fail(
                $"Müsaitlik saati kliniğin çalışma saatleri ({vet.Clinic.OpeningTime:HH\\:mm} - {vet.Clinic.ClosingTime:HH\\:mm}) içinde olmalıdır.");
        }

        var sameDaySlots = await _db.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId && a.DayOfWeek == availability.DayOfWeek)
            .ToListAsync();

        var hasOverlap = sameDaySlots.Any(slot =>
            slot.StartTime < availability.EndTime && availability.StartTime < slot.EndTime);

        if (hasOverlap)
            return ServiceResult<VetAvailability>.Fail("Seçilen gün ve saat aralığı hekimin mevcut bir müsaitlik dilimiyle çakışıyor.");

        _db.VetAvailabilities.Add(availability);
        await _db.SaveChangesAsync();
        return ServiceResult<VetAvailability>.Ok(availability);
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId)
    {
        var existing = await _db.VetAvailabilities.FindAsync(availabilityId);
        if (existing is null)
            return ServiceResult.Fail("Müsaitlik kaydı bulunamadı.");

        _db.VetAvailabilities.Remove(existing);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}