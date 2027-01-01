using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // One sheet = one month (form HR/S08/F07)
    [Table("attendance_sheets")]
    public class AttendanceSheet
    {
        [Key]
        public int Id { get; set; }

        [Column("year")]
        public int Year { get; set; }

        [Column("month")]
        public int Month { get; set; }

        // "اعداد مدير الموارد البشرية"
        [Column("prepared_by_id")]
        public int PreparedById { get; set; }
        public Worker PreparedBy { get; set; } = null!;

        // "اعتماد مدير الجودة": filled on approval
        [Column("approved_by_id")]
        public int? ApprovedById { get; set; }
        public Worker? ApprovedBy { get; set; }

        [Column("approval_date")]
        public DateOnly? ApprovalDate { get; set; }

        [Column("status")]
        public AttendanceSheetStatus Status { get; set; } = AttendanceSheetStatus.Draft;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public List<AttendanceEntry> Entries { get; set; } = new();
    }
}