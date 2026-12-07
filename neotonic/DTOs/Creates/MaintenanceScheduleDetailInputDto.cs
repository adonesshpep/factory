using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class MaintenanceScheduleDetailInputDto
    {
        [Required, Range(1, int.MaxValue)] public int MachineId { get; set; }
        [Required, Range(1, 12)] public int Month { get; set; }
        [Required, Range(1, 4)] public int Week { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
    }
}