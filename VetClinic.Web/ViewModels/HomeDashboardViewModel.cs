using VetClinic.Web.Models.Dtos;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.ViewModels;

public class HomeDashboardViewModel
{
    public bool IsAuthenticated { get; set; }
    public string RoleMode { get; set; } = "Guest"; // Guest | Admin | Veteriner | Uye
    public string DisplayName { get; set; } = string.Empty;

    // Ziyaretçi vitrini (veya genel özet)
    public List<Clinic> Clinics { get; set; } = new();
    public List<ServiceItem> FeaturedServices { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();

    // Admin Dashboard
    public ClinicStatsDto? AdminStats { get; set; }
    public List<Appointment> PendingAppointments { get; set; } = new();

    // Veteriner Dashboard
    public Veterinarian? VetProfile { get; set; }
    public List<Appointment> TodayAppointments { get; set; } = new();
    public int VetPendingCount { get; set; }
    public int VetApprovedCount { get; set; }
    public int VetCompletedCount { get; set; }

    // Üye Dashboard
    public List<Pet> MyPets { get; set; } = new();

    // Ortak (Admin / Veteriner / Üye)
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<VaccinationRecord> UpcomingVaccinations { get; set; } = new();
}