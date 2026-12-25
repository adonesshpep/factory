using System.ComponentModel.DataAnnotations;

public class UpdateFillingCertificateDto
{
    [MaxLength(1000)] public string? Notes { get; set; }
}