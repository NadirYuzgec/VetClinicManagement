using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.ViewModels;

public class PetFormViewModel
{
    public int Id { get; set; }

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

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.05, 250, ErrorMessage = "Kilo 0.05 ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar / Alerjiler")]
    public string? Notes { get; set; }

    public string? ExistingPhotoUrl { get; set; }

    [Display(Name = "Fotoğraf (JPG/PNG/WEBP, maks. 2 MB)")]
    public IFormFile? PhotoFile { get; set; }
}

public class PetDetailsViewModel
{
    public Pet Pet { get; set; } = null!;
    public List<VaccinationRecord> Vaccinations { get; set; } = new();
    public bool CanEditPet { get; set; }
    public bool CanManageVaccinations { get; set; }
}

public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Required]
    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDueDate { get; set; }

    [Display(Name = "Uygulayan Veteriner Hekim (İsteğe Bağlı)")]
    public int? AdministeredByVetId { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar / Seri No")]
    public string? Notes { get; set; }

    public List<SelectListItem> Veterinarians { get; set; } = new();
}