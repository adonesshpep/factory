using neotonic.Models;

public class FillingCertificateResponseDto
{
    public int Id { get; set; }
    public long Number { get; set; }
    public int SampleId { get; set; }
    public string SampleNumber { get; set; } = string.Empty;
    public SampleTypes SampleType { get; set; }
    public string SampleTypeNameEn { get; set; } = string.Empty;
    public string SampleTypeNameAr { get; set; } = string.Empty;
    public bool? MatchSpecifications { get; set; }

    public int? SupplierId { get; set; }
    public string? SupplierNumber { get; set; }
    public string? SupplierNameEn { get; set; }
    public string? SupplierNameAr { get; set; }

    public int? ContractReviewId { get; set; }
    public string? ContractReviewNumber { get; set; }

    public int? MaterialId { get; set; }
    public string? MaterialNumber { get; set; }
    public string? MaterialNameEn { get; set; }
    public string? MaterialNameAr { get; set; }

    public int? UomId { get; set; }
    public string? UomBarcode { get; set; }

    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public string UserId { get; set; } = string.Empty;
}