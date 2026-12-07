using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("maintenance_schedule_details")]
    [Index(nameof(MaintenanceScheduleId), nameof(MachineId), nameof(Month), nameof(Week),
           IsUnique = true, Name = "ix_maintenance_schedule_details_cell")]
    public class MaintenanceScheduleDetail
    {
        [Key]
        public int Id { get; set; }

        public int MaintenanceScheduleId { get; set; }
        [ForeignKey(nameof(MaintenanceScheduleId))]
        public MaintenanceSchedule MaintenanceSchedule { get; set; } = null!;

        public int MachineId { get; set; }
        [ForeignKey(nameof(MachineId))]
        public Machine Machine { get; set; } = null!;

        [Column("month")]
        public int Month { get; set; }

        [Column("week")]
        public int Week { get; set; }

        [MaxLength(1000)]
        [Column("notes")]
        public string? Notes { get; set; }

        [Column("completed_at")]
        public DateTime? CompletedAt { get; set; }

        [MaxLength(450)]
        [Column("completed_by_user_id")]
        public string? CompletedByUserId { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}