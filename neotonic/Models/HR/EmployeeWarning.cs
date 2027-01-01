using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    [Table("employee_warnings")]
    [Index(nameof(WorkerId), nameof(WarningNumber))]
    [Index(nameof(WarningDate))]
    public class EmployeeWarning
    {
        [Key]
        public int Id { get; set; }

        // The employee receiving the warning
        [Column("worker_id")]
        public int WorkerId { get; set; }
        public Worker Worker { get; set; } = null!;

        // "مدير الموارد البشرية" who issues the notice
        [Column("issued_by_id")]
        public int IssuedById { get; set; }
        public Worker IssuedBy { get; set; } = null!;

        // "الإنذار رقم": entered by HR (see next-number endpoint)
        [Column("warning_number")]
        public int WarningNumber { get; set; }

        [Column("warning_date")]
        public DateOnly WarningDate { get; set; }

        [Required]
        [MaxLength(1000)]
        [Column("reason")]
        public string Reason { get; set; } = string.Empty;

        [Column("status")]
        public WarningStatus Status { get; set; } = WarningStatus.Pending;

        // "المدير العام": filled when the warning is approved or rejected
        [Column("decided_by_id")]
        public int? DecidedById { get; set; }
        public Worker? DecidedBy { get; set; }

        [Column("decision_date")]
        public DateOnly? DecisionDate { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}