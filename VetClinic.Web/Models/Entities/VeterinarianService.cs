namespace VetClinic.Web.Models.Entities;

// Veteriner <-> Hizmet Çoktan Çoğa (M:N) ara tablosu
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceItemId { get; set; }
    public ServiceItem ServiceItem { get; set; } = null!;
}