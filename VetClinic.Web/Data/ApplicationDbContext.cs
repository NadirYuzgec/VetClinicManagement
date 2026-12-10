using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ServiceItem
        builder.Entity<ServiceItem>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(10, 2);
            entity.HasOne(s => s.Clinic)
                  .WithMany(c => c.Services)
                  .HasForeignKey(s => s.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Veterinarian (1-1 ApplicationUser, N-1 Clinic)
        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();
            entity.HasOne(v => v.Clinic)
                  .WithMany(c => c.Veterinarians)
                  .HasForeignKey(v => v.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.User)
                  .WithOne(u => u.VeterinarianProfile)
                  .HasForeignKey<Veterinarian>(v => v.UserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // VeterinarianService (M:N composite PK)
        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ServiceItemId });

            entity.HasOne(vs => vs.Veterinarian)
                  .WithMany(v => v.VeterinarianServices)
                  .HasForeignKey(vs => vs.VeterinarianId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.ServiceItem)
                  .WithMany(s => s.VeterinarianServices)
                  .HasForeignKey(vs => vs.ServiceItemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // VetAvailability
        builder.Entity<VetAvailability>(entity =>
        {
            entity.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
            entity.HasOne(a => a.Veterinarian)
                  .WithMany(v => v.Availabilities)
                  .HasForeignKey(a => a.VeterinarianId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Pet
        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(6, 2);
            entity.HasIndex(p => p.OwnerId);
            entity.HasOne(p => p.Owner)
                  .WithMany(u => u.Pets)
                  .HasForeignKey(p => p.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // VaccinationRecord
        builder.Entity<VaccinationRecord>(entity =>
        {
            entity.HasIndex(v => new { v.PetId, v.NextDueDate });
            entity.HasOne(v => v.Pet)
                  .WithMany(p => p.Vaccinations)
                  .HasForeignKey(v => v.PetId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.AdministeredByVet)
                  .WithMany(vet => vet.AdministeredVaccinations)
                  .HasForeignKey(v => v.AdministeredByVetId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Appointment
        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Price).HasPrecision(10, 2);

            // Çakışma kontrolü (overlap query) için bileşik indeks
            entity.HasIndex(a => new { a.VeterinarianId, a.StartTime, a.EndTime });
            entity.HasIndex(a => a.PetId);

            entity.HasOne(a => a.Clinic)
                  .WithMany(c => c.Appointments)
                  .HasForeignKey(a => a.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Pet)
                  .WithMany(p => p.Appointments)
                  .HasForeignKey(a => a.PetId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                  .WithMany(v => v.Appointments)
                  .HasForeignKey(a => a.VeterinarianId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.ServiceItem)
                  .WithMany(s => s.Appointments)
                  .HasForeignKey(a => a.ServiceItemId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}