using System.ComponentModel.DataAnnotations;

public class CreateFillingCertificateDto
{
    [Range(1, long.MaxValue)] public long? Number { get; set; }
    [Required, Range(1, int.MaxValue)] public int SampleId { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}