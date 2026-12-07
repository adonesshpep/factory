using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class ChangeScheduleStatusDto
    {
        [Required, EnumDataType(typeof(MaintenanceScheduleStatuses))]
        public MaintenanceScheduleStatuses? Status { get; set; }
    }
}