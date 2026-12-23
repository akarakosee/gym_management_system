namespace FitnessCenter.Web.Models
{
    public class TrainerModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string EmergencyPhone { get; set; } = string.Empty;
        public List<string> Specialties { get; set; } = new();
        public List<string> ServiceTypes { get; set; } = new();
        public string Status { get; set; } = "Aktif";
        public int TotalAppointments { get; set; }  // Onaylı + Tamamlanmış randevu sayısı
        public string ImageUrl { get; set; } = string.Empty;
    }

    public class TrainersData
    {
        public List<TrainerModel> Trainers { get; set; } = new();
    }
}
