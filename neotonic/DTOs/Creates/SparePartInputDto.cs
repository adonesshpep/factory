using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class SparePartInputDto
    {
        [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
        [MaxLength(100)] public string? SerialNumber { get; set; }
        [Required, EnumDataType(typeof(SparePartStatuses))] public SparePartStatuses? Status { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
    }
}