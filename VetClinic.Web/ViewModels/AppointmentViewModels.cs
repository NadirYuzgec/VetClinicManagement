using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Services;

namespace VetClinic.Web.ViewModels;

public class AppointmentIndexViewModel
{
    public List<Appointment> Appointments { get; set; } = new();
    public AppointmentStatus? SelectedStatus { get; set; }
    public string PageTitle { get; set; } = "Randevular";
    public bool CanBook { get; set; }
}

public class AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceItemId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Tarih")]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Lütfen uygun bir saat dilimi seçiniz.")]
    [Display(Name = "Saat Dilimi")]
    public string SelectedStartTime { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Şikayet / Ön Bilgi (İsteğe Bağlı)")]
    public string? OwnerNotes { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Services { get; set; } = new();
    public List<SelectListItem> Veterinarians { get; set; } = new();
    public List<AvailableSlotDto> AvailableSlots { get; set; } = new();
}

public class AppointmentDetailsViewModel
{
    public Appointment Appointment { get; set; } = null!;
    public bool CanVetManage { get; set; }
    public bool CanOwnerCancel { get; set; }
}

public static class AppointmentViewHelpers
{
    public static string GetStatusLabel(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string GetStatusBadgeClass(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Approved => "bg-primary",
        AppointmentStatus.Rejected => "bg-danger",
        AppointmentStatus.Completed => "bg-success",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };
}