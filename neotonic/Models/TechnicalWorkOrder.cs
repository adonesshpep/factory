using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("technical_work_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_technical_work_orders_number")]
    public class TechnicalWorkOrder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("number")]
        public long Number { get; set; }

        [Column("order_date")]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int DepartmentId { get; set; }
        [ForeignKey(nameof(DepartmentId))]
        public Department Department { get; set; } = null!;

        [Required, MaxLength(200)]
        [Column("location")]
        public string Location { get; set; } = string.Empty;

        [Column("job_nature")]
        public JobNatures JobNature { get; set; }

        [Column("repair_nature")]
        public RepairNatures RepairNature { get; set; }

        [Required, MaxLength(4000)]
        [Column("required_job")]
        public string RequiredJob { get; set; } = string.Empty;

        [Column("status")]
        public TechnicalWorkOrderStatuses Status { get; set; } = TechnicalWorkOrderStatuses.New;

        // ---- step 2 ----
        [Column("received_at")]
        public DateTime? ReceivedAt { get; set; }

        [Column("estimated_period_hours")]
        public int? EstimatedPeriodHours { get; set; }

        // ---- step 3 ----
        public int? MachineId { get; set; }
        [ForeignKey(nameof(MachineId))]
        public Machine? Machine { get; set; }

        [Column("fix_type")]
        public FixTypes? FixType { get; set; }

        public int? TechnicianId { get; set; }
        [ForeignKey(nameof(TechnicianId))]
        public Worker? Technician { get; set; }

        [MaxLength(4000)]
        [Column("repair_notes")]
        public string? RepairNotes { get; set; }

        [Column("completed_at")]
        public DateTime? CompletedAt { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public ICollection<TechnicalWorkOrderSparePart> SpareParts { get; set; } = new List<TechnicalWorkOrderSparePart>();
    }
}