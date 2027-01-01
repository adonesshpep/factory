using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class ManpowerPlanLineDto
    {
        public int DepartmentId { get; set; }

        [Range(0, 100000)]
        public int ExistingCount { get; set; }

        [Range(0, 100000)]
        public int NeededCount { get; set; }

        [MaxLength(1000)]
        public string? RequiredCompetencies { get; set; }

        [MaxLength(200)]
        public string? NeedTiming { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }

    // Used for both create and update. On update the list of lines replaces the old one:
    // listed departments are created or updated, the others are removed from the plan.
    public class SaveManpowerPlanDto
    {
        [Range(2000, 2100)]
        public int Year { get; set; }

        public int PreparedById { get; set; }

        // Defaults to today when not sent
        public DateOnly? PreparedDate { get; set; }

        [Required]
        public List<ManpowerPlanLineDto> Lines { get; set; } = new();
    }

    // The general manager's approval
    public class ManpowerPlanApprovalDto
    {
        public int ApprovedById { get; set; }
    }

    public class ManpowerPlanLineResponseDto
    {
        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public int ExistingCount { get; set; }
        public int NeededCount { get; set; }

        // existing + needed
        public int TotalCount { get; set; }

        public string? RequiredCompetencies { get; set; }
        public string? NeedTiming { get; set; }
        public string? Notes { get; set; }
    }

    public class ManpowerPlanResponseDto
    {
        public int Id { get; set; }
        public int Year { get; set; }

        public int PreparedById { get; set; }
        public string PreparedByNameEn { get; set; } = string.Empty;
        public string PreparedByNameAr { get; set; } = string.Empty;
        public DateOnly PreparedDate { get; set; }

        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;

        public int? ApprovedById { get; set; }
        public string? ApprovedByNameEn { get; set; }
        public string? ApprovedByNameAr { get; set; }
        public DateOnly? ApprovalDate { get; set; }

        public bool IsActive { get; set; }

        // totals of all the departments
        public int TotalExisting { get; set; }
        public int TotalNeeded { get; set; }
        public int TotalCount { get; set; }

        public List<ManpowerPlanLineResponseDto> Lines { get; set; } = new();
    }
}