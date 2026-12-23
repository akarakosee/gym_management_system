using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class TrainerService
    {
        private readonly FitnessDbContext _context;

        public TrainerService(FitnessDbContext context)
        {
            _context = context;
        }

        public List<TrainerModel> GetAllTrainers()
        {
            var trainers = _context.Trainers
                .Include(t => t.Specialties)
                .ToList();
            return trainers.Select(t => MapToTrainerModel(t)).ToList();
        }

        public List<TrainerModel> GetActiveTrainers()
        {
            var trainers = _context.Trainers
                .Include(t => t.Specialties)
                .Where(t => t.Status == "Aktif")
                .ToList();
            return trainers.Select(t => MapToTrainerModel(t)).ToList();
        }

        public TrainerModel? GetTrainerById(int id)
        {
            var trainer = _context.Trainers
                .Include(t => t.Specialties)
                .FirstOrDefault(t => t.Id == id);
            return trainer != null ? MapToTrainerModel(trainer) : null;
        }

        public int GetActiveTrainerCount()
        {
            return _context.Trainers.Count(t => t.Status == "Aktif");
        }

        public (bool Success, string Message) DeleteTrainer(int id)
        {
            var trainer = _context.Trainers.FirstOrDefault(t => t.Id == id);
            
            if (trainer == null)
                return (false, "Antrenör bulunamadı.");
            
            _context.Trainers.Remove(trainer);
            _context.SaveChanges();
            
            return (true, $"{trainer.Name} başarıyla silindi.");
        }

        public (bool Success, string Message) UpdateTrainer(int id, string name, string email, string phone, string emergencyPhone, string status)
        {
            var trainer = _context.Trainers.FirstOrDefault(t => t.Id == id);
            
            if (trainer == null)
                return (false, "Antrenör bulunamadı.");
            
            trainer.Name = name;
            trainer.Email = email;
            trainer.Phone = phone;
            trainer.EmergencyPhone = emergencyPhone;
            trainer.Status = status;
            
            _context.SaveChanges();
            
            return (true, $"{trainer.Name} başarıyla güncellendi.");
        }

        public (bool Success, string Message, int NewId) CreateTrainer(string name, string email, string phone, string emergencyPhone, List<string> specialties, string status)
        {
            var trainer = new Trainer
            {
                Name = name,
                Email = email,
                Phone = phone,
                EmergencyPhone = emergencyPhone ?? "",
                Status = status ?? "Aktif",
                TotalAppointments = 0,
                ImageUrl = null
            };
            
            _context.Trainers.Add(trainer);
            _context.SaveChanges();

            if (specialties != null)
            {
                foreach (var specialty in specialties)
                {
                    _context.TrainerSpecialties.Add(new TrainerSpecialty
                    {
                        TrainerId = trainer.Id,
                        Specialty = specialty
                    });
                }
                _context.SaveChanges();
            }
            
            return (true, $"{name} başarıyla oluşturuldu.", trainer.Id);
        }

        public void UpdateTotalAppointments(int trainerId)
        {
            var trainer = _context.Trainers.FirstOrDefault(t => t.Id == trainerId);
            if (trainer == null) return;

            var count = _context.Appointments
                .Count(a => a.TrainerId == trainerId && 
                           (a.Status == "Approved" || a.Status == "Completed"));
            
            trainer.TotalAppointments = count;
            _context.SaveChanges();
        }

        public void RecalculateAllTotalAppointments()
        {
            var trainers = _context.Trainers.ToList();
            foreach (var trainer in trainers)
            {
                var count = _context.Appointments
                    .Count(a => a.TrainerId == trainer.Id && 
                               (a.Status == "Approved" || a.Status == "Completed"));
                trainer.TotalAppointments = count;
            }
            _context.SaveChanges();
        }

        private static TrainerModel MapToTrainerModel(Trainer t)
        {
            return new TrainerModel
            {
                Id = t.Id,
                Name = t.Name,
                Email = t.Email ?? "",
                Phone = t.Phone ?? "",
                EmergencyPhone = t.EmergencyPhone ?? "",
                Specialties = t.Specialties?.Select(s => s.Specialty).ToList() ?? new List<string>(),
                ServiceTypes = new List<string> { "Birebir" },
                Status = t.Status,
                TotalAppointments = t.TotalAppointments,
                ImageUrl = t.ImageUrl ?? ""
            };
        }
    }
}
