using neotonic.Models.HR;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class CreateAttendanceSheetDto
    {
        [Range(2000, 2100)]
        public int Year { get; set; }

        [Range(1, 12)]
        public int Month { get; set; }

        public int PreparedById { get; set; }
    }

    // Year and month cannot change after creation
    public class UpdateAttendanceSheetDto
    {
        public int PreparedById { get; set; }
    }

    public class AttendanceEntryDto
    {
        public int WorkerId { get; set; }
        public DateOnly Date { get; set; }
        public AttendanceStatus Status { get; set; }

        // only allowed when Status is Present
        public TimeOnly? CheckIn { get; set; }
        public TimeOnly? CheckOut { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }
    }

    // Creates or updates the listed cells (cells not listed are left as they are)
    public class SaveAttendanceEntriesDto
    {
        [Required]
        public List<AttendanceEntryDto> Entries { get; set; } = new();
    }

    // The quality manager's approval
    public class AttendanceApprovalDto
    {
        public int ApprovedById { get; set; }
    }

    public class AttendanceDayDto
    {
        public DateOnly Date { get; set; }
        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;
        public TimeOnly? CheckIn { get; set; }
        public TimeOnly? CheckOut { get; set; }
        public string? Note { get; set; }
    }

    // One row of the paper grid
    public class AttendanceRowDto
    {
        public int WorkerId { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;
        public List<AttendanceDayDto> Days { get; set; } = new();
    }

    public class AttendanceSheetResponseDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }

        public int PreparedById { get; set; }
        public string PreparedByNameEn { get; set; } = string.Empty;
        public string PreparedByNameAr { get; set; } = string.Empty;

        public int Status { get; set; }
        public string StatusNameAr { get; set; } = string.Empty;
        public string StatusNameEn { get; set; } = string.Empty;

        public int? ApprovedById { get; set; }
        public string? ApprovedByNameEn { get; set; }
        public string? ApprovedByNameAr { get; set; }
        public DateOnly? ApprovalDate { get; set; }

        public bool IsActive { get; set; }

        // Empty in the list endpoint, filled in get-by-id
        public List<AttendanceRowDto> Rows { get; set; } = new();
    }
}