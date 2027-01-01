using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // One row of the grid: one department
    [Table("manpower_plan_lines")]
    [Index(nameof(ManpowerPlanId), nameof(DepartmentId), IsUnique = true)]
    public class ManpowerPlanLine
    {
        [Key]
        public int Id { get; set; }

        [Column("manpower_plan_id")]
        public int ManpowerPlanId { get; set; }
        public ManpowerPlan ManpowerPlan { get; set; } = null!;

        [Column("department_id")]
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        // "الموجود"
        [Column("existing_count")]
        public int ExistingCount { get; set; }

        // "الاحتياج"
        [Column("needed_count")]
        public int NeededCount { get; set; }

        // "الكفاءات المطلوبة"
        [MaxLength(1000)]
        [Column("required_competencies")]
        public string? RequiredCompetencies { get; set; }

        // "موعد الاحتياج"
        [MaxLength(200)]
        [Column("need_timing")]
        public string? NeedTiming { get; set; }

        // "ملاحظات"
        [MaxLength(1000)]
        [Column("notes")]
        public string? Notes { get; set; }
    }
}