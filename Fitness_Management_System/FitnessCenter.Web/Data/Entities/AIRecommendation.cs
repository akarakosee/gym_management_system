using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FitnessCenter.Web.Data.Entities
{
    [Table("ai_recommendations")]
    public class AIRecommendation
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("input_weight")]
        public decimal? InputWeight { get; set; }

        [Column("input_height")]
        public decimal? InputHeight { get; set; }

        [Column("input_body_fat")]
        public decimal? InputBodyFat { get; set; }

        [MaxLength(100)]
        [Column("input_goal")]
        public string? InputGoal { get; set; }

        [Required]
        [Column("recommendation_text")]
        public string RecommendationText { get; set; } = null!;

        [MaxLength(50)]
        [Column("model_version")]
        public string? ModelVersion { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("UserId")]
        public User User { get; set; } = null!;
    }
}
