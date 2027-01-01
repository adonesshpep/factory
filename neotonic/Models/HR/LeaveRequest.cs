using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Leave request (form HR/S08/F05)
    [Table("leave_requests")]
    [Index(nameof(WorkerId), nameof(StartDate))]
    public class LeaveRequest
    {
        [Key]
        public int Id { get; set; }

        // "اسم الموظف"
        [Column("worker_id")]
        public int WorkerId { get; set; }
        public Worker Worker { get; set; } = null!;

        // "التاريخ"
        [Column("request_date")]
        public DateOnly RequestDate { get; set; }

        // "السيد مدير قسم ..."
        [Column("department_id")]
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        // "مكان العمل"
        [MaxLength(150)]
        [Column("work_place")]
        public string? WorkPlace { get; set; }

        // "الصفة الوظيفية"
        [Required]
        [MaxLength(150)]
        [Column("job_title")]
        public string JobTitle { get; set; } = string.Empty;

        [Column("start_date")]
        public DateOnly StartDate { get; set; }

        [Column("end_date")]
        public DateOnly EndDate { get; set; }

        // "وذلك بسبب"
        [Required]
        [MaxLength(1000)]
        [Column("reason")]
        public string Reason { get; set; } = string.Empty;

        [Column("status")]
        public LeaveRequestStatus Status { get; set; } = LeaveRequestStatus.Pending;

        // "المدير المختص"
        [Column("manager_id")]
        public int? ManagerId { get; set; }
        public Worker? Manager { get; set; }

        [Column("manager_decision_date")]
        public DateOnly? ManagerDecisionDate { get; set; }

        // "مدير الموارد البشرية"
        [Column("hr_manager_id")]
        public int? HrManagerId { get; set; }
        public Worker? HrManager { get; set; }

        [Column("hr_decision_date")]
        public DateOnly? HrDecisionDate { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}