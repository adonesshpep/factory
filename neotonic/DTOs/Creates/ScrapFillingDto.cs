using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class ScrapFillingDto
    {
        [Required, Range(1, int.MaxValue)] public int FillingMaterialUomId { get; set; }
        [Required, Range(1, int.MaxValue)] public int Units { get; set; }
        [MaxLength(1000)] public string? Reason { get; set; }
    }
}