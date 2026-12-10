using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class VetAvailability
{
    public int Id { get; set; }

    [Required]
    public int VeterinarianId { get; set; }

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Required]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    public bool IsAvailable { get; set; } = true;

    // Navigation Properties
    public Veterinarian Veterinarian { get; set; } = null!;
}