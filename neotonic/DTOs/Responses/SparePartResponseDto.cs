using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class SparePartResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public SparePartStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }
}