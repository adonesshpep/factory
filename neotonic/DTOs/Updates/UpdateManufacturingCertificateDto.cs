using System.ComponentModel.DataAnnotations;
using neotonic.DTOs.Creates;

namespace neotonic.DTOs.Updates
{
    public class UpdateManufacturingCertificateDto
    {
        [Range(1, int.MaxValue)] public int? WorkerId { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }

        // null = don't touch. Non-empty list = full replace. Only allowed while Result == Pending.
        [MinLength(1)]
        public List<ManufacturingCertificateFieldInputDto>? Fields { get; set; }
    }
}