using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Required]
    public int ClinicId { get; set; }

    [Required]
    public int PetId { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    public int ServiceItemId { get; set; }

    [Required]
    [Display(Name = "Başlangıç Zamanı")]
    public DateTime StartTime { get; set; }

    [Required]
    [Display(Name = "Bitiş Zamanı")]
    public DateTime EndTime { get; set; }

    // Randevu anındaki hizmet süresi ve ücretinin anlık kopyası (snapshot)
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Hayvan Sahibi Notu")]
    public string? OwnerNotes { get; set; }

    [StringLength(1500)]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [StringLength(300)]
    [Display(Name = "Red / İptal Nedeni")]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public Clinic Clinic { get; set; } = null!;
    public Pet Pet { get; set; } = null!;
    public Veterinarian Veterinarian { get; set; } = null!;
    public ServiceItem ServiceItem { get; set; } = null!;
}