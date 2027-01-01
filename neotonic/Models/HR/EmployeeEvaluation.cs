using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    [Table("employee_evaluations")]
    [Index(nameof(EvaluationDate))]
    public class EmployeeEvaluation
    {
        [Key]
        public int Id { get; set; }

        // The employee being evaluated
        [Column("worker_id")]
        public int WorkerId { get; set; }
        public Worker Worker { get; set; } = null!;

        // "التقييم بواسطة"
        [Column("evaluator_id")]
        public int EvaluatorId { get; set; }
        public Worker Evaluator { get; set; } = null!;

        [Column("department_id")]
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        [Required]
        [MaxLength(150)]
        [Column("job_title")]
        public string JobTitle { get; set; } = string.Empty;

        [Column("evaluation_type")]
        public EvaluationType EvaluationType { get; set; }

        [Column("evaluation_date")]
        public DateOnly EvaluationDate { get; set; }

        [Column("hire_date")]
        public DateOnly HireDate { get; set; }

        // "عدد التنبيهات" / "عدد المكافآت"
        [Column("warnings_count")]
        public int WarningsCount { get; set; }

        [Column("rewards_count")]
        public int RewardsCount { get; set; }

        // Written by the employee after seeing the result
        [MaxLength(2000)]
        [Column("employee_comment")]
        public string? EmployeeComment { get; set; }

        // ---- evaluator recommendations ----
        [Column("needs_training")]
        public bool NeedsTraining { get; set; }

        [MaxLength(500)]
        [Column("training_description")]
        public string? TrainingDescription { get; set; }

        [Column("recommend_job_transfer")]
        public bool RecommendJobTransfer { get; set; }

        [Column("recommend_department_transfer")]
        public bool RecommendDepartmentTransfer { get; set; }

        [Column("recommend_termination")]
        public bool RecommendTermination { get; set; }

        [MaxLength(2000)]
        [Column("evaluator_opinion")]
        public string? EvaluatorOpinion { get; set; }

        // "قرار الإدارة"
        [MaxLength(2000)]
        [Column("management_decision")]
        public string? ManagementDecision { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public List<EmployeeEvaluationScore> Scores { get; set; } = new();
    }
}