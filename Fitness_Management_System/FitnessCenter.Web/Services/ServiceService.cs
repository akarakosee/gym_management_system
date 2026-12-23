using Microsoft.EntityFrameworkCore;
using FitnessCenter.Web.Data;
using FitnessCenter.Web.Data.Entities;
using FitnessCenter.Web.Models;

namespace FitnessCenter.Web.Services
{
    public class ServiceService
    {
        private readonly FitnessDbContext _context;

        public ServiceService(FitnessDbContext context)
        {
            _context = context;
        }

        public List<ServiceModel> GetAllServices()
        {
            return _context.Services
                .Select(s => MapToServiceModel(s))
                .ToList();
        }

        public List<ServiceModel> GetActiveServices()
        {
            return _context.Services
                .Where(s => s.IsActive)
                .Select(s => MapToServiceModel(s))
                .ToList();
        }

        public ServiceModel? GetServiceById(int id)
        {
            var service = _context.Services.FirstOrDefault(s => s.Id == id);
            return service != null ? MapToServiceModel(service) : null;
        }

        public ServiceModel? GetServiceByName(string name)
        {
            var service = _context.Services.FirstOrDefault(s => s.Name.ToLower() == name.ToLower());
            return service != null ? MapToServiceModel(service) : null;
        }

        public (bool success, string message, int id) CreateService(string name, string description, int duration, decimal price, string icon, string color)
        {
            if (_context.Services.Any(s => s.Name.ToLower() == name.ToLower()))
            {
                return (false, "Bu isimde bir hizmet zaten mevcut.", 0);
            }

            var service = new Service
            {
                Name = name,
                Description = description,
                DurationMinutes = duration,
                Price = price,
                Icon = icon,
                Color = color,
                IsActive = true
            };

            _context.Services.Add(service);
            _context.SaveChanges();

            return (true, "Hizmet başarıyla eklendi.", service.Id);
        }

        public (bool success, string message) UpdateService(int id, string name, string description, int duration, decimal price, string icon, string color, bool isActive)
        {
            var service = _context.Services.FirstOrDefault(s => s.Id == id);

            if (service == null)
                return (false, "Hizmet bulunamadı.");

            if (_context.Services.Any(s => s.Id != id && s.Name.ToLower() == name.ToLower()))
                return (false, "Bu isimde bir hizmet zaten mevcut.");

            service.Name = name;
            service.Description = description;
            service.DurationMinutes = duration;
            service.Price = price;
            service.Icon = icon;
            service.Color = color;
            service.IsActive = isActive;

            _context.SaveChanges();
            return (true, "Hizmet başarıyla güncellendi.");
        }

        public (bool success, string message) DeleteService(int id)
        {
            var service = _context.Services.FirstOrDefault(s => s.Id == id);

            if (service == null)
                return (false, "Hizmet bulunamadı.");

            _context.Services.Remove(service);
            _context.SaveChanges();
            return (true, "Hizmet başarıyla silindi.");
        }

        private static ServiceModel MapToServiceModel(Service s)
        {
            return new ServiceModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description ?? "",
                Duration = s.DurationMinutes,
                Price = s.Price,
                Icon = s.Icon,
                Color = s.Color,
                IsActive = s.IsActive
            };
        }
    }
}
