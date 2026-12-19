namespace neotonic.DTOs.Responses
{
    public class ProductResponseDto
    {
        public int Id { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string ProductNumber { get; set; } = string.Empty;
        public string AccountingCode { get; set; } = string.Empty;
        public string? LotCode { get; set; }
        public string? Notes { get; set; }
        public int? ImpurityMaterialId { get; set; }
        public string? ImpurityMaterialNumber { get; set; }
        public string? ImpurityMaterialNameEn { get; set; }
        public string? ImpurityMaterialNameAr { get; set; }

        public int? SedimentaryMaterialId { get; set; }
        public string? SedimentaryMaterialNumber { get; set; }
        public string? SedimentaryMaterialNameEn { get; set; }
        public string? SedimentaryMaterialNameAr { get; set; }
        public int CategoryId { get; set; }
        public string CategoryNameEn { get; set; } = string.Empty;
        public string CategoryNameAr { get; set; } = string.Empty;
        public int? ProtocolId { get; set; }
        public string? ProtocolNumber { get; set; }
        public string? ProtocolNameEn { get; set; }
        public string? ProtocolNameAr { get; set; }
        public bool IsActive { get; set; }
        public bool IsSerialized { get; set; }
    }
}
