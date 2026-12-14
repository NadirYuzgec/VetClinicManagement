using System.Data;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int veterinarianId, int serviceItemId, DateOnly date)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
            return [];

        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive && v.Clinic.IsActive);

        if (vet is null)
            return [];

        // Hekim bu hizmeti veriyor mu?
        if (!vet.VeterinarianServices.Any(vs => vs.ServiceItemId == serviceItemId))
            return [];

        var service = await _db.ServiceItems
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceItemId && s.ClinicId == vet.ClinicId && s.IsActive);

        if (service is null)
            return [];

        var dayAvailabilities = vet.Availabilities
            .Where(a => a.IsAvailable && a.DayOfWeek == date.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToList();

        if (!dayAvailabilities.Any())
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // O günkü çakışma yaratan aktif randevuları getir
        var blockingAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId
                && a.Status != AppointmentStatus.Rejected
                && a.Status != AppointmentStatus.Cancelled
                && a.StartTime < dayEnd
                && a.EndTime > dayStart)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(15);
        var slots = new List<AvailableSlotDto>();

        foreach (var window in dayAvailabilities)
        {
            var windowStart = date.ToDateTime(window.StartTime);
            var windowEnd = date.ToDateTime(window.EndTime);

            for (var cursor = windowStart; cursor.Add(duration) <= windowEnd; cursor = cursor.Add(step))
            {
                if (cursor <= now)
                    continue;

                var slotEnd = cursor.Add(duration);
                var isOccupied = blockingAppointments.Any(a => a.StartTime < slotEnd && cursor < a.EndTime);

                if (!isOccupied)
                {
                    slots.Add(new AvailableSlotDto(
                        cursor,
                        slotEnd,
                        $"{cursor:HH:mm} - {slotEnd:HH:mm}"));
                }
            }
        }

        return slots;
    }

    public async Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null)
    {
        var query = BaseQuery();
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.OrderByDescending(a => a.StartTime).ToListAsync();
    }

    public async Task<List<Appointment>> GetForOwnerAsync(string ownerId, AppointmentStatus? status = null)
    {
        var query = BaseQuery().Where(a => a.Pet.OwnerId == ownerId);
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.OrderByDescending(a => a.StartTime).ToListAsync();
    }

    public async Task<List<Appointment>> GetForVeterinarianAsync(int veterinarianId, AppointmentStatus? status = null)
    {
        var query = BaseQuery().Where(a => a.VeterinarianId == veterinarianId);
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await query.OrderByDescending(a => a.StartTime).ToListAsync();
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        return await BaseQuery().FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<ServiceResult<Appointment>> CreateAsync(
        CreateAppointmentRequest request,
        string currentUserId,
        bool isAdmin)
    {
        if (request.StartTime <= DateTime.Now)
            return ServiceResult<Appointment>.Fail("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");

        var pet = await _db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.PetId);
        if (pet is null)
            return ServiceResult<Appointment>.Fail("Seçilen evcil hayvan bulunamadı.");

        // IDOR Koruması: Üye yalnızca kendi evcil hayvanı adına randevu alabilir
        if (!isAdmin && pet.OwnerId != currentUserId)
            return ServiceResult<Appointment>.Forbidden("Yalnızca kendi evcil hayvanlarınız için randevu alabilirsiniz.");

        var vet = await _db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId);

        if (vet is null || !vet.IsActive || !vet.Clinic.IsActive)
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim veya klinik şu anda aktif değil.");

        var service = await _db.ServiceItems
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceItemId && s.IsActive);

        if (service is null || service.ClinicId != vet.ClinicId)
            return ServiceResult<Appointment>.Fail("Seçilen hizmet bu klinikte aktif değil.");

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceItemId == service.Id))
            return ServiceResult<Appointment>.Fail("Seçilen veteriner hekim bu hizmeti vermemektedir.");

        var startTime = request.StartTime;
        var endTime = startTime.AddMinutes(service.DurationMinutes);

        if (startTime.Date != endTime.Date)
            return ServiceResult<Appointment>.Fail("Randevu süresi gün sonunu aşamaz.");

        var reqStart = TimeOnly.FromDateTime(startTime);
        var reqEnd = TimeOnly.FromDateTime(endTime);

        var withinAvailability = vet.Availabilities.Any(a =>
            a.IsAvailable &&
            a.DayOfWeek == startTime.DayOfWeek &&
            reqStart >= a.StartTime &&
            reqEnd <= a.EndTime);

        if (!withinAvailability)
            return ServiceResult<Appointment>.Fail("Seçilen saat aralığı hekimin çalışma/müsaitlik saatleri dışındadır.");

        // Eşzamanlı çift rezervasyonu (race condition) önlemek için Serializable transaction
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var vetConflict = await _db.Appointments.AnyAsync(a =>
            a.VeterinarianId == vet.Id &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            a.StartTime < endTime &&
            startTime < a.EndTime);

        if (vetConflict)
            return ServiceResult<Appointment>.Fail("Seçilen saat aralığında veteriner hekimin başka bir randevusu bulunmaktadır.");

        var petConflict = await _db.Appointments.AnyAsync(a =>
            a.PetId == pet.Id &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            a.StartTime < endTime &&
            startTime < a.EndTime);

        if (petConflict)
            return ServiceResult<Appointment>.Fail($"{pet.Name} için aynı saat aralığında zaten aktif bir randevu mevcut.");

        var appointment = new Appointment
        {
            ClinicId = vet.ClinicId,
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ServiceItemId = service.Id,
            StartTime = startTime,
            EndTime = endTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = request.OwnerNotes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<Appointment>.Ok(appointment);
    }

    public async Task<ServiceResult> ApproveAsync(int appointmentId, string currentUserId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
            return ServiceResult.Forbidden("Yalnızca ilgili veteriner hekim veya yönetici randevuyu onaylayabilir.");

        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");

        var hasApprovedOverlap = await _db.Appointments.AnyAsync(a =>
            a.Id != appointment.Id &&
            a.VeterinarianId == appointment.VeterinarianId &&
            a.Status == AppointmentStatus.Approved &&
            a.StartTime < appointment.EndTime &&
            appointment.StartTime < a.EndTime);

        if (hasApprovedOverlap)
            return ServiceResult.Fail("Bu saat aralığında onaylanmış başka bir randevu bulunduğu için onaylanamıyor.");

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectionReason = null;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int appointmentId, string? reason, string currentUserId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
            return ServiceResult.Forbidden("Yalnızca ilgili veteriner hekim veya yönetici randevuyu reddedebilir.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Fail("Tamamlanmış veya iptal edilmiş randevular reddedilemez.");

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectionReason = string.IsNullOrWhiteSpace(reason)
            ? "Veteriner hekim tarafından reddedildi."
            : reason.Trim();

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(int appointmentId, string? examinationNotes, string currentUserId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
            return ServiceResult.Forbidden("Yalnızca ilgili veteriner hekim veya yönetici muayene kaydı girebilir.");

        if (appointment.Status is not (AppointmentStatus.Approved or AppointmentStatus.Pending))
            return ServiceResult.Fail("Yalnızca onaylı veya bekleyen randevular tamamlanabilir.");

        appointment.Status = AppointmentStatus.Completed;
        if (!string.IsNullOrWhiteSpace(examinationNotes))
            appointment.ExaminationNotes = examinationNotes.Trim();

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelByOwnerAsync(int appointmentId, string? reason, string currentUserId, bool isAdmin)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!isAdmin && appointment.Pet.OwnerId != currentUserId)
            return ServiceResult.Forbidden("Yalnızca randevu sahibi veya yönetici randevuyu iptal edebilir.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.RejectionReason = string.IsNullOrWhiteSpace(reason)
            ? "Hayvan sahibi tarafından iptal edildi."
            : reason.Trim();

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private IQueryable<Appointment> BaseQuery()
    {
        return _db.Appointments
            .Include(a => a.Clinic)
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .AsNoTracking();
    }
}