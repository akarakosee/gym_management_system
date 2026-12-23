using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FitnessCenter.Web.Data.Entities
{
    [Table("appointments")]
    public class Appointment
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("member_id")]
        public int MemberId { get; set; }

        [Column("trainer_id")]
        public int TrainerId { get; set; }

        [Column("service_id")]
        public int ServiceId { get; set; }

        [Column("appointment_date")]
        public DateOnly AppointmentDate { get; set; }

        [Column("start_time")]
        public TimeOnly StartTime { get; set; }

        [Column("end_time")]
        public TimeOnly EndTime { get; set; }

        [Column("duration_minutes")]
        public int DurationMinutes { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("status")]
        public string Status { get; set; } = "Pending";

        [Required]
        [MaxLength(100)]
        [Column("member_name_snapshot")]
        public string MemberNameSnapshot { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        [Column("trainer_name_snapshot")]
        public string TrainerNameSnapshot { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        [Column("service_name_snapshot")]
        public string ServiceNameSnapshot { get; set; } = null!;

        [Column("price_snapshot")]
        public decimal PriceSnapshot { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("MemberId")]
        public User Member { get; set; } = null!;

        [ForeignKey("TrainerId")]
        public Trainer Trainer { get; set; } = null!;

        [ForeignKey("ServiceId")]
        public Service Service { get; set; } = null!;

        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
