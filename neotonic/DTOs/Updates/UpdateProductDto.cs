using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateProductDto
    {
        [MaxLength(200)] public string? NameEn { get; set; }
        [MaxLength(200)] public string? NameAr { get; set; }

        [MaxLength(50)] public string? ProductNumber { get; set; }
        [MaxLength(50)] public string? AccountingCode { get; set; }
        [MaxLength(50)] public string? LotCode { get; set; }
        [Range(1, int.MaxValue)] public int? ProtocolId { get; set; }
        public ProductKinds? Kind { get; set; }
        [Range(typeof(decimal), "0.001", "999999999999999")] public decimal? Weight { get; set; }
        [Range(1, int.MaxValue)] public int? SourceProductId { get; set; }
        public string? Notes { get; set; }
        [Range(1, int.MaxValue)] public int? ImpurityMaterialId { get; set; }
        [Range(1, int.MaxValue)] public int? SedimentaryMaterialId { get; set; }

        [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
        public bool? IsSerialized { get; set; }
    }
}
