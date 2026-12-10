using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public int ClinicId { get; set; }

    // Identity hesabı ile 1-1 eşleşme (Veteriner rolü ile giriş için)
    public string? UserId { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Diploma / Sicil No")]
    public string? LicenseNumber { get; set; }

    [StringLength(500)]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation Properties
    public Clinic Clinic { get; set; } = null!;
    public ApplicationUser? User { get; set; }
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<VaccinationRecord> AdministeredVaccinations { get; set; } = new List<VaccinationRecord>();
}