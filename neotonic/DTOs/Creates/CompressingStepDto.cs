using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CompressingStepDto
    {
        
        [Required, Range(typeof(decimal), "-100", "100")] public decimal Temperature { get; set; }
        [Required, Range(typeof(decimal), "0", "100")] public decimal HumidityPercentage { get; set; }
        [Required, Range(typeof(decimal), "0", "999999999999999")] public decimal ImpurityWeight { get; set; }
        [Required, Range(typeof(decimal), "0", "999999999999999")] public decimal SedimentaryWeight { get; set; }
        [Required, Range(typeof(decimal), "0", "999999999999999")] public decimal ProductWeight { get; set; }
        [Required, Range(1, int.MaxValue)] public int ManufacturingSampleId { get; set; }
        [Required, Range(1, int.MaxValue)] public int CompressionDuration { get; set; }
        [Required, Range(1, int.MaxValue)] public int WorkerId { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
    }
}