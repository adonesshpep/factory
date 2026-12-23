using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateProductDto
    {
            [MaxLength(200)] public string? NameEn { get; set; }
            [MaxLength(200)] public string? NameAr { get; set; }

            [Required, MaxLength(50)] public string ProductNumber { get; set; } = string.Empty;
            [Required, MaxLength(50)] public string AccountingCode { get; set; } = string.Empty;

        [Range(1, int.MaxValue)] public int? ProtocolId { get; set; }
        [MaxLength(50)] public string? LotCode { get; set; }
        [Required] public ProductKinds Kind { get; set; } = ProductKinds.Storage;
        [Range(typeof(decimal), "0.001", "999999999999999")] public decimal? Weight { get; set; }
        [Range(1, int.MaxValue)] public int? SourceProductId { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        [Range(1, int.MaxValue)] public int? ImpurityMaterialId { get; set; }
        [Range(1, int.MaxValue)] public int? SedimentaryMaterialId { get; set; }

        [Range(1, int.MaxValue)] public int CategoryId { get; set; }
            [Required] public bool IsSerialized { get; set; }
        }
}
