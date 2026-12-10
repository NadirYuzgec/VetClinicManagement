using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }

    [Required]
    public int PetId { get; set; }

    public int? AdministeredByVetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Açıklama / Not")]
    public string? Notes { get; set; }

    // Navigation Properties
    public Pet Pet { get; set; } = null!;
    public Veterinarian? AdministeredByVet { get; set; }
}