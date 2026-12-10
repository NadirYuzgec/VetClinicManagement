using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur (örn. Kedi, Köpek).")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(0.05, 250, ErrorMessage = "Kilo 0.05 ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [StringLength(300)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoUrl { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public ApplicationUser Owner { get; set; } = null!;
    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}