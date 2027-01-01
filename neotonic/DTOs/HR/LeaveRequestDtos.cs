using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    // Used for both create and update
    public class SaveLeaveRequestDto
    {
        public int WorkerId { get; set; }

        // Defaults to today when not sent
        public DateOnly? RequestDate { get; set; }

        public int DepartmentId { get; set; }

        [MaxLength(150)]
        public string? WorkPlace { get; set; }

        [Required, MaxLength(150)]
        public string JobTitle { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }

        // last day of the leave (included)
        public DateOnly EndDate { get; set; }

        [Required, MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;
    }

    // Used by both the department manager and the HR manager
    public class LeaveDecisionDto
    {
        public int DecidedById { get; set; }

        // true = approve, false = reject
        public bool Approve { get; set; }
    }

    public class LeaveRequestResponseDto
    {
        public int Id { get; set; }

        public int WorkerId { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;

        public DateOnly RequestDate { get; set; }

        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public string? WorkPlace { get; set; }
        public string JobTitle { get; set; } = string.Empty;

        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }

        // both the first and the last day are counted
        public int DaysCount { get; set; }

        public string Reason { get; set; } = string.Empty;

        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;

        public int? ManagerId { get; set; }
        public string? ManagerNameEn { get; set; }
        public string? ManagerNameAr { get; set; }
        public DateOnly? ManagerDecisionDate { get; set; }

        public int? HrManagerId { get; set; }
        public string? HrManagerNameEn { get; set; }
        public string? HrManagerNameAr { get; set; }
        public DateOnly? HrDecisionDate { get; set; }

        public bool IsActive { get; set; }
    }
}