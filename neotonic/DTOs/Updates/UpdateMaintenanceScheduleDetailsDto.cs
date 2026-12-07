using neotonic.DTOs.Creates;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateMaintenanceScheduleDetailsDto
    {
        [Required]
        public List<MaintenanceScheduleDetailInputDto> Details { get; set; } = new();
    }
}