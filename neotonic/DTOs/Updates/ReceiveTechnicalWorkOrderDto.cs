using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class ReceiveTechnicalWorkOrderDto
    {
        [Required] public DateTime? ReceivedAt { get; set; }
        [Required, Range(1, int.MaxValue)] public int? EstimatedPeriodHours { get; set; }
    }
}