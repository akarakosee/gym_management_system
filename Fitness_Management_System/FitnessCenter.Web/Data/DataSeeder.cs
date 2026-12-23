using System.Text.Json;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitnessCenter.Web.Data
{
    public static class DataSeeder
    {
        // JSON dosyalarından veritabanına ilk verileri aktarıyorum
        public static async Task SeedFromJsonAsync(FitnessDbContext context, IWebHostEnvironment environment)
        {
            var dataPath = Path.Combine(environment.WebRootPath, "data");
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            await SeedGymsAsync(context, dataPath, options);
            await SeedServicesAsync(context, dataPath, options);
            await SeedTrainersAsync(context, dataPath, options);
            await SeedUsersAsync(context, dataPath, options);
            await SeedAppointmentsAsync(context, dataPath, options);
            await SeedNotificationsAsync(context, dataPath, options);
        }

        private static async Task SeedGymsAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Gyms.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "gyms.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<GymsJsonData>(json, options);
            
            if (data?.Gyms == null) return;

            foreach (var gym in data.Gyms)
            {
                context.Gyms.Add(new Gym
                {
                    Id = gym.Id,
                    Name = gym.Name,
                    Description = gym.Description,
                    Address = gym.Address,
                    Phone = gym.Phone,
                    Capacity = gym.Capacity,
                    IsActive = gym.IsActive
                });
            }

            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('gyms_id_seq', (SELECT MAX(id) FROM gyms))");
        }

        private static async Task SeedServicesAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Services.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "services.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<ServicesJsonData>(json, options);
            
            if (data?.Services == null) return;

            foreach (var svc in data.Services)
            {
                context.Services.Add(new Service
                {
                    Id = svc.Id,
                    Name = svc.Name,
                    Description = svc.Description,
                    DurationMinutes = svc.Duration,
                    Price = svc.Price,
                    Icon = svc.Icon,
                    Color = svc.Color,
                    IsActive = svc.IsActive
                });
            }

            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('services_id_seq', (SELECT MAX(id) FROM services))");
        }

        private static async Task SeedTrainersAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Trainers.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "trainers.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<TrainersJsonData>(json, options);
            
            if (data?.Trainers == null) return;

            foreach (var trainer in data.Trainers)
            {
                var trainerEntity = new Trainer
                {
                    Id = trainer.Id,
                    Name = trainer.Name,
                    Email = trainer.Email,
                    Phone = trainer.Phone,
                    EmergencyPhone = trainer.EmergencyPhone,
                    Status = trainer.Status,
                    ImageUrl = trainer.ImageUrl
                };
                
                context.Trainers.Add(trainerEntity);

                if (trainer.Specialties != null)
                {
                    foreach (var specialty in trainer.Specialties)
                    {
                        context.TrainerSpecialties.Add(new TrainerSpecialty
                        {
                            TrainerId = trainer.Id,
                            Specialty = specialty
                        });
                    }
                }
            }

            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('trainers_id_seq', (SELECT MAX(id) FROM trainers))");
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('trainer_specialties_id_seq', (SELECT MAX(id) FROM trainer_specialties))");
        }

        private static async Task SeedUsersAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Users.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "users.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<UsersJsonData>(json, options);

            int userId = 1;

            if (data?.Admins != null)
            {
                foreach (var admin in data.Admins)
                {
                    context.Users.Add(CreateUserEntity(admin, userId++, "Admin"));
                }
            }

            if (data?.Members != null)
            {
                foreach (var member in data.Members)
                {
                    context.Users.Add(CreateUserEntity(member, userId++, "Member"));
                }
            }

            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('users_id_seq', (SELECT MAX(id) FROM users))");
        }

        private static User CreateUserEntity(UserJsonModel user, int id, string role)
        {
            DateOnly? birthDate = null;
            if (!string.IsNullOrEmpty(user.BirthDate) && DateOnly.TryParse(user.BirthDate, out var bd))
            {
                birthDate = bd;
            }

            DateOnly joinDate = DateOnly.FromDateTime(DateTime.Today);
            if (!string.IsNullOrEmpty(user.JoinDate) && DateOnly.TryParse(user.JoinDate, out var jd))
            {
                joinDate = jd;
            }

            DateTime? upgradeRequestAt = null;
            if (!string.IsNullOrEmpty(user.UpgradeRequestDate) && DateTime.TryParse(user.UpgradeRequestDate, out var urd))
            {
                upgradeRequestAt = DateTime.SpecifyKind(urd, DateTimeKind.Utc);
            }

            return new User
            {
                Id = id,
                Email = user.Email,
                PasswordHash = user.Password,
                Name = user.Name,
                Phone = string.IsNullOrEmpty(user.Phone) ? null : user.Phone,
                BirthDate = birthDate,
                Role = role,
                WeightKg = user.Weight.HasValue ? (decimal)user.Weight.Value : null,
                HeightCm = user.Height.HasValue ? (decimal)user.Height.Value : null,
                BodyFatPct = user.BodyFatPercentage.HasValue ? (decimal)user.BodyFatPercentage.Value : null,
                MembershipType = user.MembershipType ?? "Normal",
                PendingUpgrade = user.PendingUpgrade,
                UpgradeRequestAt = upgradeRequestAt,
                IsActive = user.IsActive,
                JoinDate = joinDate
            };
        }

        private static async Task SeedAppointmentsAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Appointments.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "appointments.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<AppointmentsJsonData>(json, options);
            
            if (data?.Appointments == null) return;

            var userEmailToId = await context.Users.ToDictionaryAsync(u => u.Email.ToLower(), u => u.Id);
            var serviceNameToEntity = await context.Services.ToDictionaryAsync(s => s.Name.ToLower(), s => s);

            foreach (var apt in data.Appointments)
            {
                if (!userEmailToId.TryGetValue(apt.MemberEmail.ToLower(), out var memberId))
                {
                    continue;
                }

                if (!serviceNameToEntity.TryGetValue(apt.Service.ToLower(), out var service))
                {
                    continue;
                }

                if (!DateOnly.TryParse(apt.Date, out var appointmentDate)) continue;
                if (!TimeOnly.TryParse(apt.StartTime, out var startTime)) continue;
                if (!TimeOnly.TryParse(apt.EndTime, out var endTime)) continue;

                context.Appointments.Add(new Appointment
                {
                    Id = apt.Id,
                    MemberId = memberId,
                    TrainerId = apt.TrainerId,
                    ServiceId = service.Id,
                    AppointmentDate = appointmentDate,
                    StartTime = startTime,
                    EndTime = endTime,
                    DurationMinutes = apt.Duration,
                    Status = apt.Status,
                    MemberNameSnapshot = apt.MemberName,
                    TrainerNameSnapshot = apt.TrainerName,
                    ServiceNameSnapshot = apt.Service,
                    PriceSnapshot = service.Price,
                    CreatedAt = apt.CreatedAt.Kind == DateTimeKind.Local 
                        ? DateTime.SpecifyKind(apt.CreatedAt, DateTimeKind.Utc) 
                        : apt.CreatedAt.ToUniversalTime()
                });
            }

            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval('appointments_id_seq', (SELECT MAX(id) FROM appointments))");
        }

        private static async Task SeedNotificationsAsync(FitnessDbContext context, string dataPath, JsonSerializerOptions options)
        {
            if (await context.Notifications.AnyAsync()) return;

            var filePath = Path.Combine(dataPath, "notifications.json");
            if (!File.Exists(filePath)) return;

            var json = await File.ReadAllTextAsync(filePath);
            var data = JsonSerializer.Deserialize<NotificationsJsonData>(json, options);
            
            if (data?.Notifications == null) return;

            var userEmailToId = await context.Users.ToDictionaryAsync(u => u.Email.ToLower(), u => u.Id);

            foreach (var notif in data.Notifications)
            {
                if (!userEmailToId.TryGetValue(notif.UserEmail.ToLower(), out var userId))
                {
                    continue;
                }

                context.Notifications.Add(new Notification
                {
                    Id = notif.Id,
                    UserId = userId,
                    AppointmentId = notif.AppointmentId > 0 ? notif.AppointmentId : null,
                    Message = notif.Message,
                    Type = notif.Type,
                    IsRead = notif.IsRead,
                    CreatedAt = notif.CreatedAt.Kind == DateTimeKind.Local 
                        ? DateTime.SpecifyKind(notif.CreatedAt, DateTimeKind.Utc) 
                        : notif.CreatedAt.ToUniversalTime()
                });
            }

            await context.SaveChangesAsync();
        }

        #region JSON Data Classes

        private class GymsJsonData
        {
            public List<GymJson>? Gyms { get; set; }
        }

        private class GymJson
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string? Description { get; set; }
            public string Address { get; set; } = "";
            public string? Phone { get; set; }
            public int Capacity { get; set; } = 50;
            public bool IsActive { get; set; } = true;
        }

        private class ServicesJsonData
        {
            public List<ServiceJson>? Services { get; set; }
        }

        private class ServiceJson
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string? Description { get; set; }
            public int Duration { get; set; }
            public decimal Price { get; set; }
            public string Icon { get; set; } = "fitness_center";
            public string Color { get; set; } = "primary";
            public bool IsActive { get; set; } = true;
        }

        private class TrainersJsonData
        {
            public List<TrainerJson>? Trainers { get; set; }
        }

        private class TrainerJson
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? EmergencyPhone { get; set; }
            public List<string>? Specialties { get; set; }
            public string Status { get; set; } = "Aktif";
            public double Rating { get; set; }
            public int TotalClients { get; set; }
            public string? ImageUrl { get; set; }
        }

        private class UsersJsonData
        {
            public List<UserJsonModel>? Admins { get; set; }
            public List<UserJsonModel>? Members { get; set; }
        }

        private class UserJsonModel
        {
            public string Email { get; set; } = "";
            public string Password { get; set; } = "";
            public string Name { get; set; } = "";
            public string? Phone { get; set; }
            public string? BirthDate { get; set; }
            public double? Weight { get; set; }
            public double? Height { get; set; }
            public double? BodyFatPercentage { get; set; }
            public string? MembershipType { get; set; }
            public bool PendingUpgrade { get; set; }
            public string? UpgradeRequestDate { get; set; }
            public bool IsActive { get; set; } = true;
            public string? JoinDate { get; set; }
        }

        private class AppointmentsJsonData
        {
            public List<AppointmentJson>? Appointments { get; set; }
        }

        private class AppointmentJson
        {
            public int Id { get; set; }
            public string MemberName { get; set; } = "";
            public string MemberEmail { get; set; } = "";
            public int TrainerId { get; set; }
            public string TrainerName { get; set; } = "";
            public string Service { get; set; } = "";
            public string Date { get; set; } = "";
            public string StartTime { get; set; } = "";
            public string EndTime { get; set; } = "";
            public int Duration { get; set; }
            public string Status { get; set; } = "Pending";
            public DateTime CreatedAt { get; set; }
        }

        private class NotificationsJsonData
        {
            public List<NotificationJson>? Notifications { get; set; }
        }

        private class NotificationJson
        {
            public int Id { get; set; }
            public string UserEmail { get; set; } = "";
            public int AppointmentId { get; set; }
            public string Message { get; set; } = "";
            public string Type { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public bool IsRead { get; set; }
        }

        #endregion
    }
}
