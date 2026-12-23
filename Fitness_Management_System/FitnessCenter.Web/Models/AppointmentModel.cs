namespace FitnessCenter.Web.Models
{
    public class AppointmentModel
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public int TrainerId { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public string Service { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Approved, Active, Completed, Cancelled, Rejected
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class AppointmentsData
    {
        public List<AppointmentModel> Appointments { get; set; } = new();
        public int NextId { get; set; } = 1;
    }
}
