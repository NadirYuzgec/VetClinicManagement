using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300)]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Phone]
    [StringLength(25)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    public bool IsActive { get; set; } = true;

    // Navigation Properties
    public ICollection<ServiceItem> Services { get; set; } = new List<ServiceItem>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}