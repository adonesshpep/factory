using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Resignation request (form HR/S08/F02)
    [Table("resignation_requests")]
    [Index(nameof(EffectiveDate))]
    public class ResignationRequest
    {
        [Key]
        public int Id { get; set; }

        // The employee resigning
        [Column("worker_id")]
        public int WorkerId { get; set; }
        public Worker Worker { get; set; } = null!;

        // "بن ..."
        [MaxLength(100)]
        [Column("father_name")]
        public string? FatherName { get; set; }

        [Column("department_id")]
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        // "بوظيفة"
        [Required]
        [MaxLength(150)]
        [Column("job_title")]
        public string JobTitle { get; set; } = string.Empty;

        // "وذلك بسبب"
        [Required]
        [MaxLength(1000)]
        [Column("reason")]
        public string Reason { get; set; } = string.Empty;

        // "في ../../..": the date the request is written
        [Column("request_date")]
        public DateOnly RequestDate { get; set; }

        // "اعتبارا من تاريخ"
        [Column("effective_date")]
        public DateOnly EffectiveDate { get; set; }

        // "دون إجبار أو إكراه بل بملء إرادتي"
        [Column("voluntary_declaration")]
        public bool VoluntaryDeclaration { get; set; }

        [Column("status")]
        public ResignationStatus Status { get; set; } = ResignationStatus.PendingHr;

        // "مدير الموارد البشرية"
        [Column("hr_manager_id")]
        public int? HrManagerId { get; set; }
        public Worker? HrManager { get; set; }

        [Column("hr_decision_date")]
        public DateOnly? HrDecisionDate { get; set; }

        // "المدير العام"
        [Column("general_manager_id")]
        public int? GeneralManagerId { get; set; }
        public Worker? GeneralManager { get; set; }

        [Column("general_manager_decision_date")]
        public DateOnly? GeneralManagerDecisionDate { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}