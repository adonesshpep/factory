using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class MaintenanceScheduleResponseDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public MaintenanceScheduleStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<MaintenanceScheduleDetailResponseDto> Details { get; set; } = new();
    }
}