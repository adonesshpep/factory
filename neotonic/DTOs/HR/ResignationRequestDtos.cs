using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    // Used for both create and update
    public class SaveResignationRequestDto
    {
        public int WorkerId { get; set; }

        [MaxLength(100)]
        public string? FatherName { get; set; }

        public int DepartmentId { get; set; }

        [Required, MaxLength(150)]
        public string JobTitle { get; set; } = string.Empty;

        [Required, MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;

        // Defaults to today when not sent
        public DateOnly? RequestDate { get; set; }

        public DateOnly EffectiveDate { get; set; }

        // must be true: the employee confirms he resigns of his own free will
        public bool VoluntaryDeclaration { get; set; }
    }

    // Used by both the HR manager and the general manager
    public class ResignationDecisionDto
    {
        public int DecidedById { get; set; }

        // true = approve, false = reject
        public bool Approve { get; set; }
    }

    public class ResignationRequestResponseDto
    {
        public int Id { get; set; }

        public int WorkerId { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;
        public string? FatherName { get; set; }

        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public string JobTitle { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;

        public DateOnly RequestDate { get; set; }
        public DateOnly EffectiveDate { get; set; }
        public bool VoluntaryDeclaration { get; set; }

        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;

        public int? HrManagerId { get; set; }
        public string? HrManagerNameEn { get; set; }
        public string? HrManagerNameAr { get; set; }
        public DateOnly? HrDecisionDate { get; set; }

        public int? GeneralManagerId { get; set; }
        public string? GeneralManagerNameEn { get; set; }
        public string? GeneralManagerNameAr { get; set; }
        public DateOnly? GeneralManagerDecisionDate { get; set; }

        public bool IsActive { get; set; }
    }
}