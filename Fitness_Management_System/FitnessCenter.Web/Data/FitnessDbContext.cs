using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data.Entities;

namespace FitnessCenter.Web.Data
{
    public class FitnessDbContext : DbContext
    {
        public FitnessDbContext(DbContextOptions<FitnessDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Gym> Gyms { get; set; } = null!;
        public DbSet<Trainer> Trainers { get; set; } = null!;
        public DbSet<TrainerSpecialty> TrainerSpecialties { get; set; } = null!;
        public DbSet<Service> Services { get; set; } = null!;
        public DbSet<Appointment> Appointments { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<AIRecommendation> AIRecommendations { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Role).HasDefaultValue("Member");
                entity.Property(e => e.MembershipType).HasDefaultValue("Normal");
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.PendingUpgrade).HasDefaultValue(false);
            });

            modelBuilder.Entity<Gym>(entity =>
            {
                entity.HasIndex(e => e.Name).IsUnique();
                entity.Property(e => e.Capacity).HasDefaultValue(50);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
            });

            modelBuilder.Entity<Trainer>(entity =>
            {
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Status).HasDefaultValue("Aktif");
                entity.Property(e => e.TotalAppointments).HasDefaultValue(0);
            });

            modelBuilder.Entity<TrainerSpecialty>(entity =>
            {
                entity.HasIndex(e => new { e.TrainerId, e.Specialty }).IsUnique();
                entity.HasOne(e => e.Trainer)
                    .WithMany(t => t.Specialties)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Service>(entity =>
            {
                entity.HasIndex(e => e.Name).IsUnique();
                entity.Property(e => e.Icon).HasDefaultValue("fitness_center");
                entity.Property(e => e.Color).HasDefaultValue("primary");
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.Price).HasPrecision(10, 2);
            });

            // Randevu tablosu yapılandırması
            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.HasIndex(e => new { e.TrainerId, e.AppointmentDate, e.StartTime }).IsUnique();
                entity.HasIndex(e => e.AppointmentDate);
                entity.HasIndex(e => e.CreatedAt);
                entity.Property(e => e.Status).HasDefaultValue("Pending");
                entity.Property(e => e.PriceSnapshot).HasPrecision(10, 2);

                entity.HasOne(e => e.Member)
                    .WithMany(u => u.Appointments)
                    .HasForeignKey(e => e.MemberId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasOne(e => e.Trainer)
                    .WithMany(t => t.Appointments)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasOne(e => e.Service)
                    .WithMany(s => s.Appointments)
                    .HasForeignKey(e => e.ServiceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.IsRead);
                entity.Property(e => e.IsRead).HasDefaultValue(false);

                entity.HasOne(e => e.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.Appointment)
                    .WithMany(a => a.Notifications)
                    .HasForeignKey(e => e.AppointmentId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AIRecommendation>(entity =>
            {
                entity.HasIndex(e => e.CreatedAt);
                entity.Property(e => e.InputWeight).HasPrecision(5, 2);
                entity.Property(e => e.InputHeight).HasPrecision(5, 2);
                entity.Property(e => e.InputBodyFat).HasPrecision(5, 2);

                entity.HasOne(e => e.User)
                    .WithMany(u => u.AIRecommendations)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                var updatedAtProperty = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "UpdatedAt");
                if (updatedAtProperty != null)
                {
                    updatedAtProperty.CurrentValue = DateTime.UtcNow;
                }

                if (entry.State == EntityState.Added)
                {
                    var createdAtProperty = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "CreatedAt");
                    if (createdAtProperty != null && createdAtProperty.CurrentValue == null)
                    {
                        createdAtProperty.CurrentValue = DateTime.UtcNow;
                    }
                }
            }
        }
    }
}
