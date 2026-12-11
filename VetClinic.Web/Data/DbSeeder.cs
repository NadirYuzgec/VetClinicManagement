using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        // 1. Bekleyen migration'ları uygula
        await db.Database.MigrateAsync();

        // 2. Rolleri oluştur
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 3. Admin hesabını oluştur (User Secrets öncelikli)
        var adminEmail = config["AdminSeed:Email"] ?? "admin@vetclinic.local";
        var adminPassword = config["AdminSeed:Password"] ?? "sau";
        await EnsureUserAsync(userManager, adminEmail, adminPassword, "Sistem Yöneticisi", Roles.Admin);

        // 4. Örnek klinik, hizmetler ve veterinerler (sadece DB boşsa)
        if (await db.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "Pati Dostu Veteriner Kliniği",
            Address = "Serdivan Merkez, İstiklal Mah. No:42",
            Phone = "0264 555 01 01",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0),
            IsActive = true
        };
        db.Clinics.Add(clinic);
        await db.SaveChangesAsync();

        var serviceItems = new List<ServiceItem>
        {
            new() { ClinicId = clinic.Id, Name = "Genel Muayene", Description = "Detaylı fiziksel muayene ve sağlık değerlendirmesi.", DurationMinutes = 30, Price = 600m },
            new() { ClinicId = clinic.Id, Name = "Karma Aşı", Description = "Kedi ve köpekler için yıllık koruyucu karma aşı uygulaması.", DurationMinutes = 20, Price = 850m },
            new() { ClinicId = clinic.Id, Name = "Kuduz Aşısı", Description = "Zorunlu yıllık kuduz aşısı ve karne işleme.", DurationMinutes = 20, Price = 550m },
            new() { ClinicId = clinic.Id, Name = "Kısırlaştırma Operasyonu", Description = "Anestezi ve operasyon sonrası gözlem dahil cerrahi işlem.", DurationMinutes = 90, Price = 4500m },
            new() { ClinicId = clinic.Id, Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği ve ağız bakımı.", DurationMinutes = 45, Price = 1800m }
        };
        db.ServiceItems.AddRange(serviceItems);
        await db.SaveChangesAsync();

        // Örnek Veteriner Identity hesapları
        var vet1User = await EnsureUserAsync(userManager, "selin.kaya@vetclinic.local", "vet123", "Vet. Hek. Selin Kaya", Roles.Veteriner);
        var vet2User = await EnsureUserAsync(userManager, "kerem.demir@vetclinic.local", "vet123", "Vet. Hek. Kerem Demir", Roles.Veteriner);

        var vet1 = new Veterinarian
        {
            ClinicId = clinic.Id,
            UserId = vet1User.Id,
            FullName = "Vet. Hek. Selin Kaya",
            Specialty = "Küçük Hayvan & Dahiliye",
            LicenseNumber = "VET-2021-1042",
            Bio = "Kedi ve köpek iç hastalıkları, aşılama ve koruyucu hekimlik uzmanı."
        };

        var vet2 = new Veterinarian
        {
            ClinicId = clinic.Id,
            UserId = vet2User.Id,
            FullName = "Vet. Hek. Kerem Demir",
            Specialty = "Cerrahi & Diş Sağlığı",
            LicenseNumber = "VET-2019-0874",
            Bio = "Yumuşak doku cerrahisi, kısırlaştırma ve ağız-diş sağlığı uzmanı."
        };

        db.Veterinarians.AddRange(vet1, vet2);
        await db.SaveChangesAsync();

        // Veteriner <-> Hizmet eşleştirmeleri
        db.VeterinarianServices.AddRange(
            new VeterinarianService { VeterinarianId = vet1.Id, ServiceItemId = serviceItems[0].Id }, // Muayene
            new VeterinarianService { VeterinarianId = vet1.Id, ServiceItemId = serviceItems[1].Id }, // Karma Aşı
            new VeterinarianService { VeterinarianId = vet1.Id, ServiceItemId = serviceItems[2].Id }, // Kuduz Aşısı
            new VeterinarianService { VeterinarianId = vet2.Id, ServiceItemId = serviceItems[0].Id }, // Muayene
            new VeterinarianService { VeterinarianId = vet2.Id, ServiceItemId = serviceItems[3].Id }, // Kısırlaştırma
            new VeterinarianService { VeterinarianId = vet2.Id, ServiceItemId = serviceItems[4].Id }  // Diş Temizliği
        );

        // Haftalık müsaitlik saatleri (Pazartesi - Cuma)
        var workDays = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday
        };

        foreach (var day in workDays)
        {
            db.VetAvailabilities.Add(new VetAvailability
            {
                VeterinarianId = vet1.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0),
                IsAvailable = true
            });

            db.VetAvailabilities.Add(new VetAvailability
            {
                VeterinarianId = vet2.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(18, 0),
                IsAvailable = true
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed kullanıcısı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}