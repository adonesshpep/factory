using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateMaintenanceScheduleDto
    {
        [Required, Range(2000, 2100)] public int Year { get; set; }
    }
}