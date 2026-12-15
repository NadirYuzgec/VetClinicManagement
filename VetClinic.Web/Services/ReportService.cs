using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ClinicStatsDto> GetDashboardStatsAsync()
    {
        var activeClinics = await _db.Clinics.CountAsync(c => c.IsActive);
        var activeVets = await _db.Veterinarians.CountAsync(v => v.IsActive);
        var totalPets = await _db.Pets.CountAsync();

        var appointments = await _db.Appointments
            .AsNoTracking()
            .Select(a => new { a.Status, a.Price, a.VeterinarianId })
            .ToListAsync();

        var totalAppointments = appointments.Count;
        var pending = appointments.Count(a => a.Status == AppointmentStatus.Pending);
        var approved = appointments.Count(a => a.Status == AppointmentStatus.Approved);
        var completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
        var cancelledOrRejected = appointments.Count(a =>
            a.Status is AppointmentStatus.Cancelled or AppointmentStatus.Rejected);

        var completedRevenue = appointments
            .Where(a => a.Status == AppointmentStatus.Completed)
            .Sum(a => a.Price);

        var cutoff = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var upcomingVaccinations = await _db.VaccinationRecords
            .CountAsync(v => v.NextDueDate.HasValue && v.NextDueDate.Value <= cutoff);

        var vetList = await _db.Veterinarians
            .Include(v => v.Clinic)
            .AsNoTracking()
            .Where(v => v.IsActive)
            .Select(v => new { v.Id, v.FullName, ClinicName = v.Clinic.Name })
            .ToListAsync();

        var workloads = vetList
            .Select(v => new VetWorkloadDto(
                v.Id,
                v.FullName,
                v.ClinicName,
                appointments.Count(a => a.VeterinarianId == v.Id),
                appointments.Count(a => a.VeterinarianId == v.Id && a.Status == AppointmentStatus.Completed)))
            .OrderByDescending(w => w.TotalAppointments)
            .ToList();

        return new ClinicStatsDto(
            activeClinics,
            activeVets,
            totalPets,
            totalAppointments,
            pending,
            approved,
            completed,
            cancelledOrRejected,
            completedRevenue,
            upcomingVaccinations,
            workloads);
    }
}