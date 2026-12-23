using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class GymService
    {
        private readonly FitnessDbContext _context;

        public GymService(FitnessDbContext context)
        {
            _context = context;
        }

        public List<GymModel> GetAllGyms()
        {
            return _context.Gyms
                .Select(g => MapToGymModel(g))
                .ToList();
        }

        public List<GymModel> GetActiveGyms()
        {
            return _context.Gyms
                .Where(g => g.IsActive)
                .Select(g => MapToGymModel(g))
                .ToList();
        }

        public GymModel? GetGymById(int id)
        {
            var gym = _context.Gyms.FirstOrDefault(g => g.Id == id);
            return gym != null ? MapToGymModel(gym) : null;
        }

        public (bool success, string message, int id) CreateGym(string name, string description, string address, string phone, int capacity)
        {
            if (_context.Gyms.Any(g => g.Name.ToLower() == name.ToLower()))
            {
                return (false, "Bu isimde bir salon zaten mevcut.", 0);
            }

            var gym = new Gym
            {
                Name = name,
                Description = description,
                Address = address,
                Phone = phone,
                Capacity = capacity > 0 ? capacity : 50,
                IsActive = true
            };

            _context.Gyms.Add(gym);
            _context.SaveChanges();

            return (true, "Salon başarıyla eklendi.", gym.Id);
        }

        public (bool success, string message) UpdateGym(int id, string name, string description, string address, string phone, int capacity, bool isActive)
        {
            var gym = _context.Gyms.FirstOrDefault(g => g.Id == id);

            if (gym == null)
                return (false, "Salon bulunamadı.");

            if (_context.Gyms.Any(g => g.Id != id && g.Name.ToLower() == name.ToLower()))
                return (false, "Bu isimde bir salon zaten mevcut.");

            gym.Name = name;
            gym.Description = description;
            gym.Address = address;
            gym.Phone = phone;
            gym.Capacity = capacity;
            gym.IsActive = isActive;

            _context.SaveChanges();
            return (true, "Salon başarıyla güncellendi.");
        }

        public (bool success, string message) DeleteGym(int id)
        {
            var gym = _context.Gyms.FirstOrDefault(g => g.Id == id);

            if (gym == null)
                return (false, "Salon bulunamadı.");

            _context.Gyms.Remove(gym);
            _context.SaveChanges();
            return (true, "Salon başarıyla silindi.");
        }

        private static GymModel MapToGymModel(Gym g)
        {
            return new GymModel
            {
                Id = g.Id,
                Name = g.Name,
                Description = g.Description ?? "",
                Address = g.Address,
                Phone = g.Phone ?? "",
                Capacity = g.Capacity,
                IsActive = g.IsActive
            };
        }
    }
}
