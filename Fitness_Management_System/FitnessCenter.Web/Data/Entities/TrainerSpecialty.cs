using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FitnessCenter.Web.Data.Entities
{
    [Table("trainer_specialties")]
    public class TrainerSpecialty
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("trainer_id")]
        public int TrainerId { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("specialty")]
        public string Specialty { get; set; } = null!;

        [ForeignKey("TrainerId")]
        public Trainer Trainer { get; set; } = null!;
    }
}
