using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class AppointmentService
    {
        private readonly FitnessDbContext _context;
        private readonly NotificationService _notificationService;

        public AppointmentService(FitnessDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }
        
        // Geçmiş randevuların durumlarını otomatik güncelliyorum
        public void AutoUpdateExpiredAppointments()
        {
            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);
            var currentTime = TimeOnly.FromDateTime(now);
            var hasChanges = false;
            
            var activeAppointments = _context.Appointments
                .Where(a => a.Status == "Approved" || a.Status == "Pending")
                .ToList();
            
            foreach (var apt in activeAppointments)
            {
                var isPast = apt.AppointmentDate < today || 
                            (apt.AppointmentDate == today && apt.StartTime < currentTime);
                
                if (isPast)
                {
                    if (apt.Status == "Approved")
                    {
                        apt.Status = "Completed";
                        hasChanges = true;
                    }
                    else if (apt.Status == "Pending")
                    {
                        apt.Status = "Rejected";
                        hasChanges = true;
                    }
                }
            }
            
            if (hasChanges)
            {
                _context.SaveChanges();
            }
        }

        private void UpdateTrainerTotalAppointments(int trainerId)
        {
            var trainer = _context.Trainers.FirstOrDefault(t => t.Id == trainerId);
            if (trainer == null) return;

            var count = _context.Appointments
                .Count(a => a.TrainerId == trainerId && 
                           (a.Status == "Approved" || a.Status == "Completed"));
            
            trainer.TotalAppointments = count;
            _context.SaveChanges();
        }

        public List<AppointmentModel> GetAllAppointments()
        {
            AutoUpdateExpiredAppointments();
            var appointments = _context.Appointments
                .OrderByDescending(a => a.CreatedAt)
                .ToList();
            return appointments.Select(a => MapToAppointmentModel(a)).ToList();
        }

        public List<AppointmentModel> GetMemberAppointments(string memberEmail)
        {
            AutoUpdateExpiredAppointments();
            
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == memberEmail.ToLower());
            if (user == null) return new List<AppointmentModel>();

            var appointments = _context.Appointments
                .Where(a => a.MemberId == user.Id)
                .OrderByDescending(a => a.CreatedAt)
                .ToList();
            return appointments.Select(a => MapToAppointmentModel(a)).ToList();
        }

        public int GetActiveAppointmentsCount(string memberEmail)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == memberEmail.ToLower());
            if (user == null) return 0;

            return _context.Appointments
                .Count(a => a.MemberId == user.Id && 
                           (a.Status == "Active" || a.Status == "Approved" || a.Status == "Pending"));
        }

        public int GetCompletedAppointmentsCount(string memberEmail)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == memberEmail.ToLower());
            if (user == null) return 0;

            return _context.Appointments.Count(a => a.MemberId == user.Id && a.Status == "Completed");
        }

        public AppointmentModel? GetAppointmentById(int id)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == id);
            return apt != null ? MapToAppointmentModel(apt) : null;
        }

        public AppointmentModel CreateAppointment(AppointmentModel appointment)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == appointment.MemberEmail.ToLower());
            if (user == null) throw new Exception("User not found");

            var service = _context.Services.FirstOrDefault(s => s.Name.ToLower() == appointment.Service.ToLower());
            if (service == null) throw new Exception("Service not found");

            var apt = new Appointment
            {
                MemberId = user.Id,
                TrainerId = appointment.TrainerId,
                ServiceId = service.Id,
                AppointmentDate = DateOnly.Parse(appointment.Date),
                StartTime = TimeOnly.Parse(appointment.StartTime),
                EndTime = TimeOnly.Parse(appointment.EndTime),
                DurationMinutes = appointment.Duration,
                Status = string.IsNullOrEmpty(appointment.Status) ? "Pending" : appointment.Status,
                MemberNameSnapshot = appointment.MemberName,
                TrainerNameSnapshot = appointment.TrainerName,
                ServiceNameSnapshot = appointment.Service,
                PriceSnapshot = service.Price,
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(apt);
            _context.SaveChanges();

            appointment.Id = apt.Id;
            appointment.CreatedAt = apt.CreatedAt;
            return appointment;
        }

        public (bool success, string message) UpdateAppointmentStatus(int id, string newStatus)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == id);
            
            if (apt == null) 
                return (false, "Randevu bulunamadı.");

            var trainerId = apt.TrainerId;
            var oldStatus = apt.Status;
            
            apt.Status = newStatus;
            _context.SaveChanges();
            
            var affectsCount = (oldStatus == "Approved" || oldStatus == "Completed") != 
                               (newStatus == "Approved" || newStatus == "Completed");
            
            if (affectsCount || newStatus == "Approved" || newStatus == "Completed")
            {
                UpdateTrainerTotalAppointments(trainerId);
            }
            
            return (true, $"Randevu durumu '{newStatus}' olarak güncellendi.");
        }

        public (bool success, string message) CancelAppointment(int id)
        {
            return UpdateAppointmentStatus(id, "Cancelled");
        }

        public (bool success, string message) ApproveAppointment(int id)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == id);
            if (apt == null)
                return (false, "Randevu bulunamadı.");
            
            if (apt.Status != "Pending" && apt.Status != "Approved")
                return (false, $"Bu randevu onaylanamaz. Mevcut durum: {apt.Status}");
            
            var result = UpdateAppointmentStatus(id, "Approved");
            
            // Üyeye bildirim gönder
            if (result.success)
            {
                var member = _context.Users.FirstOrDefault(u => u.Id == apt.MemberId);
                if (member != null)
                {
                    var message = $"🎉 Randevunuz onaylandı! {apt.AppointmentDate:dd.MM.yyyy} tarihli {apt.ServiceNameSnapshot} randevunuz onaylanmıştır.";
                    _notificationService.CreateNotification(member.Email, id, message, "appointment_approved");
                }
            }
            
            return result;
        }

        public (bool success, string message) RejectAppointment(int id)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == id);
            if (apt == null)
                return (false, "Randevu bulunamadı.");
            
            if (apt.Status == "Cancelled" || apt.Status == "Rejected")
                return (true, "Randevu zaten reddedilmiş/iptal edilmiş.");
            
            var result = UpdateAppointmentStatus(id, "Rejected");
            
            // Üyeye bildirim gönder
            if (result.success)
            {
                var member = _context.Users.FirstOrDefault(u => u.Id == apt.MemberId);
                if (member != null)
                {
                    var message = $"❌ Randevunuz reddedildi. {apt.AppointmentDate:dd.MM.yyyy} tarihli {apt.ServiceNameSnapshot} randevunuz reddedilmiştir.";
                    _notificationService.CreateNotification(member.Email, id, message, "appointment_rejected");
                }
            }
            
            return result;
        }

        public List<AppointmentModel> GetPendingAppointments()
        {
            var appointments = _context.Appointments
                .Where(a => a.Status == "Pending")
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToList();
            return appointments.Select(a => MapToAppointmentModel(a)).ToList();
        }
        
        public List<AppointmentModel> GetNewPendingAppointmentsSince(DateTime since)
        {
            var sinceUtc = since.Kind == DateTimeKind.Utc ? since : since.ToUniversalTime();
            
            var appointments = _context.Appointments
                .Where(a => a.Status == "Pending" && a.CreatedAt > sinceUtc)
                .OrderByDescending(a => a.CreatedAt)
                .ToList();
            return appointments.Select(a => MapToAppointmentModel(a)).ToList();
        }

        public (bool success, string message) UpdateAppointment(AppointmentModel updatedAppointment)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == updatedAppointment.Id);
            
            if (apt == null)
                return (false, "Randevu bulunamadı.");

            apt.ServiceNameSnapshot = updatedAppointment.Service;
            apt.TrainerId = updatedAppointment.TrainerId;
            apt.TrainerNameSnapshot = updatedAppointment.TrainerName;
            apt.AppointmentDate = DateOnly.Parse(updatedAppointment.Date);
            apt.StartTime = TimeOnly.Parse(updatedAppointment.StartTime);
            apt.EndTime = TimeOnly.Parse(updatedAppointment.EndTime);
            apt.DurationMinutes = updatedAppointment.Duration;
            apt.Status = updatedAppointment.Status;
            
            _context.SaveChanges();
            return (true, "Randevu başarıyla güncellendi.");
        }

        public (bool success, string message) DeleteAppointment(int id)
        {
            var apt = _context.Appointments.FirstOrDefault(a => a.Id == id);
            
            if (apt == null)
                return (false, "Randevu bulunamadı.");

            _context.Appointments.Remove(apt);
            _context.SaveChanges();
            return (true, "Randevu başarıyla silindi.");
        }

        public int UpdateTrainerNameInAppointments(int trainerId, string newTrainerName)
        {
            var appointments = _context.Appointments.Where(a => a.TrainerId == trainerId).ToList();
            
            foreach (var apt in appointments)
            {
                apt.TrainerNameSnapshot = newTrainerName;
            }
            
            if (appointments.Count > 0)
            {
                _context.SaveChanges();
            }
            
            return appointments.Count;
        }
        
        public void UpdateMemberNameInAppointments(string memberEmail, string newName)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email.ToLower() == memberEmail.ToLower());
            if (user == null) return;

            var appointments = _context.Appointments.Where(a => a.MemberId == user.Id).ToList();
            
            foreach (var apt in appointments)
            {
                apt.MemberNameSnapshot = newName;
            }
            
            if (appointments.Count > 0)
            {
                _context.SaveChanges();
            }
        }

        private AppointmentModel MapToAppointmentModel(Appointment a)
        {
            var member = _context.Users.FirstOrDefault(u => u.Id == a.MemberId);
            
            return new AppointmentModel
            {
                Id = a.Id,
                MemberName = a.MemberNameSnapshot,
                MemberEmail = member?.Email ?? "",
                TrainerId = a.TrainerId,
                TrainerName = a.TrainerNameSnapshot,
                Service = a.ServiceNameSnapshot,
                Date = a.AppointmentDate.ToString("yyyy-MM-dd"),
                StartTime = a.StartTime.ToString("HH:mm"),
                EndTime = a.EndTime.ToString("HH:mm"),
                Duration = a.DurationMinutes,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            };
        }
    }
}
