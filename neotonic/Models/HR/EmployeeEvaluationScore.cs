using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    [Table("employee_evaluation_scores")]
    [Index(nameof(EmployeeEvaluationId), nameof(CriterionNumber), IsUnique = true)]
    public class EmployeeEvaluationScore
    {
        [Key]
        public int Id { get; set; }

        [Column("employee_evaluation_id")]
        public int EmployeeEvaluationId { get; set; }
        public EmployeeEvaluation EmployeeEvaluation { get; set; } = null!;

        // 1..10, the criteria texts live in EvaluationCriteria (not in the DB)
        [Column("criterion_number")]
        public int CriterionNumber { get; set; }

        // 1..10
        [Column("score")]
        public int Score { get; set; }
    }
}