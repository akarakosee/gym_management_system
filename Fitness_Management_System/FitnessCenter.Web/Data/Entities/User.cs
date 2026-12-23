using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FitnessCenter.Web.Data.Entities
{
    [Table("users")]
    public class User
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        [Column("email")]
        public string Email { get; set; } = null!;

        [Required]
        [MaxLength(255)]
        [Column("password_hash")]
        public string PasswordHash { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        [Column("name")]
        public string Name { get; set; } = null!;

        [MaxLength(20)]
        [Column("phone")]
        public string? Phone { get; set; }

        [Column("birth_date")]
        public DateOnly? BirthDate { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("role")]
        public string Role { get; set; } = "Member";

        [Column("weight_kg")]
        public decimal? WeightKg { get; set; }

        [Column("height_cm")]
        public decimal? HeightCm { get; set; }

        [Column("body_fat_pct")]
        public decimal? BodyFatPct { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("membership_type")]
        public string MembershipType { get; set; } = "Normal";

        [Column("pending_upgrade")]
        public bool PendingUpgrade { get; set; } = false;

        [Column("upgrade_request_at")]
        public DateTime? UpgradeRequestAt { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("join_date")]
        public DateOnly JoinDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<AIRecommendation> AIRecommendations { get; set; } = new List<AIRecommendation>();
    }
}
