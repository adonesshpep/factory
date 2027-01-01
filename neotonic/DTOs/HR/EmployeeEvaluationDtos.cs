using neotonic.Models.HR;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class EvaluationScoreDto
    {
        [Range(1, 10)]
        public int CriterionNumber { get; set; }

        [Range(1, 10)]
        public int Score { get; set; }
    }

    // Used for both create and update
    public class SaveEmployeeEvaluationDto
    {
        [Required]
        public int WorkerId { get; set; }

        [Required]
        public int EvaluatorId { get; set; }

        [Required]
        public int DepartmentId { get; set; }

        [Required, MaxLength(150)]
        public string JobTitle { get; set; } = string.Empty;

        public EvaluationType EvaluationType { get; set; }

        // Defaults to today when not sent
        public DateOnly? EvaluationDate { get; set; }

        [Required]
        public DateOnly HireDate { get; set; }

        [Range(0, 100)]
        public int WarningsCount { get; set; }

        [Range(0, 100)]
        public int RewardsCount { get; set; }

        [Required]
        public List<EvaluationScoreDto> Scores { get; set; } = new();

        [MaxLength(2000)]
        public string? EmployeeComment { get; set; }

        public bool NeedsTraining { get; set; }

        [MaxLength(500)]
        public string? TrainingDescription { get; set; }

        public bool RecommendJobTransfer { get; set; }
        public bool RecommendDepartmentTransfer { get; set; }
        public bool RecommendTermination { get; set; }

        [MaxLength(2000)]
        public string? EvaluatorOpinion { get; set; }

        [MaxLength(2000)]
        public string? ManagementDecision { get; set; }
    }

    public class EvaluationScoreResponseDto
    {
        public int CriterionNumber { get; set; }
        public string CriterionTextAr { get; set; } = string.Empty;
        public string CriterionTextEn { get; set; } = string.Empty;
        public int Score { get; set; }
        public string RatingNameAr { get; set; } = string.Empty;
        public string RatingNameEn { get; set; } = string.Empty;
    }

    public class EmployeeEvaluationResponseDto
    {
        public int Id { get; set; }

        public int WorkerId { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;

        public int EvaluatorId { get; set; }
        public string EvaluatorNameEn { get; set; } = string.Empty;
        public string EvaluatorNameAr { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public string JobTitle { get; set; } = string.Empty;

        public int EvaluationType { get; set; }
        public string EvaluationTypeNameAr { get; set; } = string.Empty;
        public string EvaluationTypeNameEn { get; set; } = string.Empty;

        public DateOnly EvaluationDate { get; set; }
        public DateOnly HireDate { get; set; }

        public int WarningsCount { get; set; }
        public int RewardsCount { get; set; }

        // sum of the 10 scores (10..100)
        public int TotalScore { get; set; }

        // total after the warnings / rewards adjustment (0..100)
        public decimal FinalScore { get; set; }

        public int Result { get; set; }
        public string ResultNameAr { get; set; } = string.Empty;
        public string ResultNameEn { get; set; } = string.Empty;

        public List<EvaluationScoreResponseDto> Scores { get; set; } = new();

        public string? EmployeeComment { get; set; }

        public bool NeedsTraining { get; set; }
        public string? TrainingDescription { get; set; }
        public bool RecommendJobTransfer { get; set; }
        public bool RecommendDepartmentTransfer { get; set; }
        public bool RecommendTermination { get; set; }

        public string? EvaluatorOpinion { get; set; }
        public string? ManagementDecision { get; set; }

        public bool IsActive { get; set; }
    }
}