using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Job application (form HR/S08/F03)
    [Table("job_applications")]
    [Index(nameof(ApplicationDate))]
    public class JobApplication
    {
        // Also the printed serial number ("الرقم المتسلسل")
        [Key]
        public int Id { get; set; }

        // "الوظيفة المطلوبة"
        [Required]
        [MaxLength(150)]
        [Column("position_applied")]
        public string PositionApplied { get; set; } = string.Empty;

        // ---- personal data ----
        [Required]
        [MaxLength(100)]
        [Column("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        [Column("father_name")]
        public string FatherName { get; set; } = string.Empty;

        // "الكنية"
        [Required]
        [MaxLength(100)]
        [Column("last_name")]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("mother_name")]
        public string? MotherName { get; set; }

        [MaxLength(150)]
        [Column("birth_place")]
        public string? BirthPlace { get; set; }

        [Column("birth_date")]
        public DateOnly? BirthDate { get; set; }

        [MaxLength(250)]
        [Column("current_residence")]
        public string? CurrentResidence { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("phone_number")]
        public string PhoneNumber { get; set; } = string.Empty;

        // "أتم خدمة العلم (للذكور)": empty when not answered / not applicable
        [Column("completed_military_service")]
        public bool? CompletedMilitaryService { get; set; }

        [Column("marital_status")]
        public MaritalStatus? MaritalStatus { get; set; }

        // "عدد أفراد الأسرة للمتزوج"
        [Column("family_members_count")]
        public int? FamilyMembersCount { get; set; }

        // "هل تدخن؟"
        [Column("smokes")]
        public bool Smokes { get; set; }

        // "هل تعاني من أية أمراض؟" and the description when yes
        [Column("has_diseases")]
        public bool HasDiseases { get; set; }

        [MaxLength(500)]
        [Column("diseases_description")]
        public string? DiseasesDescription { get; set; }

        // ---- education and skills ----
        // "المؤهل العلمي"
        [MaxLength(150)]
        [Column("qualification")]
        public string? Qualification { get; set; }

        [Column("graduation_year")]
        public int? GraduationYear { get; set; }

        [MaxLength(50)]
        [Column("graduation_grade")]
        public string? GraduationGrade { get; set; }

        // "الدراسات العليا إن وجدت"
        [MaxLength(300)]
        [Column("postgraduate_studies")]
        public string? PostgraduateStudies { get; set; }

        // "الإلمام باستخدام الكمبيوتر"
        [Column("computer_proficiency")]
        public SkillLevel? ComputerProficiency { get; set; }

        // "برامج الكمبيوتر التي يتقنها"
        [MaxLength(500)]
        [Column("computer_programs")]
        public string? ComputerPrograms { get; set; }

        // "الخبرات والمهارات"
        [MaxLength(2000)]
        [Column("experience_and_skills")]
        public string? ExperienceAndSkills { get; set; }

        // ---- previous work ----
        // "هل عملت سابقاً؟"
        [Column("worked_before")]
        public bool WorkedBefore { get; set; }

        // "اذكر مجال العمل"
        [MaxLength(300)]
        [Column("previous_work_field")]
        public string? PreviousWorkField { get; set; }

        // "سبب تركك للعمل السابق"
        [MaxLength(500)]
        [Column("reason_for_leaving")]
        public string? ReasonForLeaving { get; set; }

        // ---- motivation ----
        // "سبب اختيارك الشركة لتقديم طلب التوظيف فيها"
        [MaxLength(1000)]
        [Column("why_this_company")]
        public string? WhyThisCompany { get; set; }

        // "هل لديك فكرة عن نظام العمل في الشركة؟"
        [Column("knows_work_system")]
        public bool KnowsWorkSystem { get; set; }

        // "تاريخ تقديم الطلب"
        [Column("application_date")]
        public DateOnly ApplicationDate { get; set; }

        // "ملاحظات الموارد البشرية" / "ملاحظات الإدارة"
        [MaxLength(2000)]
        [Column("hr_notes")]
        public string? HrNotes { get; set; }

        [MaxLength(2000)]
        [Column("management_notes")]
        public string? ManagementNotes { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public List<JobApplicationLanguage> Languages { get; set; } = new();
    }
}