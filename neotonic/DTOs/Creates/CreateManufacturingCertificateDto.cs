using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateManufacturingCertificateDto
    {
        [Range(1, long.MaxValue)] public long? Number { get; set; }

        [Required, Range(1, int.MaxValue)] public int ManufacturingOrderId { get; set; }
        [Required, Range(1, int.MaxValue)] public int SampleId { get; set; }
        [Required, Range(1, int.MaxValue)] public int StepId { get; set; }
        [Required, Range(1, int.MaxValue)] public int WorkerId { get; set; }

        [MaxLength(1000)] public string? Notes { get; set; }

        [Required, MinLength(1)]
        public List<ManufacturingCertificateFieldInputDto> Fields { get; set; } = new();
    }

    public class ManufacturingCertificateFieldInputDto
    {
        [Required, MaxLength(100)] public string NameEn { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string NameAr { get; set; } = string.Empty;
        [Required, MaxLength(500)] public string Description { get; set; } = string.Empty;
        [Required, MaxLength(200)] public string Result { get; set; } = string.Empty;
        public bool Match { get; set; }
        [MaxLength(50)] public string? Unit { get; set; }
        [Required, Range(0, int.MaxValue)] public int DisplayOrder { get; set; }
    }
}