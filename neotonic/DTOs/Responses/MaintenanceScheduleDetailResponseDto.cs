namespace neotonic.DTOs.Responses
{
    public class MaintenanceScheduleDetailResponseDto
    {
        public int Id { get; set; }
        public int MachineId { get; set; }
        public string MachineNumber { get; set; } = string.Empty;
        public string MachineNameEn { get; set; } = string.Empty;
        public string MachineNameAr { get; set; } = string.Empty;

        public int Month { get; set; }
        public int Week { get; set; }

        public string? Notes { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? CompletedByUserId { get; set; }
    }
}