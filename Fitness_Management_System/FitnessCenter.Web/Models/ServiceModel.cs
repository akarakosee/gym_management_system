using System.Collections.Generic;

namespace FitnessCenter.Web.Models
{
    public class ServiceModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Duration { get; set; } // Dakika
        public decimal Price { get; set; } // TL
        public string Icon { get; set; } = "fitness_center"; // Material icon name
        public string Color { get; set; } = "primary"; // Tailwind color
        public bool IsActive { get; set; } = true;
    }

    public class ServicesData
    {
        public List<ServiceModel> Services { get; set; } = new();
        public int NextId { get; set; } = 1;
    }
}
