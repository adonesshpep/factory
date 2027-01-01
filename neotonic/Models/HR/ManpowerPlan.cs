using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Annual manpower plan (form HR/S08/F01)
    [Table("manpower_plans")]
    public class ManpowerPlan
    {
        [Key]
        public int Id { get; set; }

        [Column("year")]
        public int Year { get; set; }

        // "مدير الموارد البشرية"
        [Column("prepared_by_id")]
        public int PreparedById { get; set; }
        public Worker PreparedBy { get; set; } = null!;

        [Column("prepared_date")]
        public DateOnly PreparedDate { get; set; }

        // "المدير العام": filled on approval
        [Column("approved_by_id")]
        public int? ApprovedById { get; set; }
        public Worker? ApprovedBy { get; set; }

        [Column("approval_date")]
        public DateOnly? ApprovalDate { get; set; }

        [Column("status")]
        public ManpowerPlanStatus Status { get; set; } = ManpowerPlanStatus.Draft;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public List<ManpowerPlanLine> Lines { get; set; } = new();
    }
}