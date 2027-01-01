using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // "اللغة الأجنبية" and "درجة إتقانها"
    [Table("job_application_languages")]
    public class JobApplicationLanguage
    {
        [Key]
        public int Id { get; set; }

        [Column("job_application_id")]
        public int JobApplicationId { get; set; }
        public JobApplication JobApplication { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        [Column("language_name")]
        public string LanguageName { get; set; } = string.Empty;

        [Column("proficiency")]
        public SkillLevel Proficiency { get; set; }
    }
}