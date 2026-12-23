using System.Collections.Generic;

namespace FitnessCenter.Web.Models
{
    public class GymModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int Capacity { get; set; } = 50;
        public bool IsActive { get; set; } = true;
    }

    public class GymsData
    {
        public List<GymModel> Gyms { get; set; } = new();
        public int NextId { get; set; } = 1;
    }
}
