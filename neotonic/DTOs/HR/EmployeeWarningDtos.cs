using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    // Used for both create and update
    public class SaveEmployeeWarningDto
    {
        public int WorkerId { get; set; }

        public int IssuedById { get; set; }

        [Range(1, 100)]
        public int WarningNumber { get; set; }

        // Defaults to today when not sent
        public DateOnly? WarningDate { get; set; }

        [Required, MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;
    }

    // The general manager's decision
    public class WarningDecisionDto
    {
        public int DecidedById { get; set; }

        // true = approve, false = reject
        public bool Approve { get; set; }
    }

    public class EmployeeWarningResponseDto
    {
        public int Id { get; set; }

        public int WorkerId { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;

        public int IssuedById { get; set; }
        public string IssuedByNameEn { get; set; } = string.Empty;
        public string IssuedByNameAr { get; set; } = string.Empty;

        public int WarningNumber { get; set; }
        public DateOnly WarningDate { get; set; }
        public string Reason { get; set; } = string.Empty;

        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;

        public int? DecidedById { get; set; }
        public string? DecidedByNameEn { get; set; }
        public string? DecidedByNameAr { get; set; }
        public DateOnly? DecisionDate { get; set; }

        public bool IsActive { get; set; }
    }
}