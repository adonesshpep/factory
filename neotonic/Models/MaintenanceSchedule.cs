using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("maintenance_schedules")]
    [Index(nameof(Year), IsUnique = true, Name = "ix_maintenance_schedules_active_year",
           AllDescending = false)]
    public class MaintenanceSchedule
    {
        [Key]
        public int Id { get; set; }

        [Column("year")]
        public int Year { get; set; }

        [Column("status")]
        public MaintenanceScheduleStatuses Status { get; set; } = MaintenanceScheduleStatuses.Draft;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<MaintenanceScheduleDetail> Details { get; set; } = new List<MaintenanceScheduleDetail>();
    }
}