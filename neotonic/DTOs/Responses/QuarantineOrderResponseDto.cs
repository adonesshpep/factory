using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class QuarantineOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }

        public int InventoryId { get; set; }
        public string InventoryCode { get; set; } = string.Empty;
        public string InventoryNameEn { get; set; } = string.Empty;
        public string InventoryNameAr { get; set; } = string.Empty;

        public InventoryZones SourceZone { get; set; }
        public string SourceZoneNameEn { get; set; } = string.Empty;
        public string SourceZoneNameAr { get; set; } = string.Empty;

        public UOMKinds Kind { get; set; }
        public string KindNameEn { get; set; } = string.Empty;
        public string KindNameAr { get; set; } = string.Empty;

        public int? MaterialId { get; set; }
        public string? MaterialNumber { get; set; }
        public string? MaterialNameEn { get; set; }
        public string? MaterialNameAr { get; set; }

        public int? ProductId { get; set; }
        public string? ProductNumber { get; set; }
        public string? ProductNameEn { get; set; }
        public string? ProductNameAr { get; set; }

        public int? CertificateId { get; set; }
        public string? CertificateNumber { get; set; }

        public QuarantineOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;

        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public List<QuarantineOrderLineResponseDto> Lines { get; set; } = new();
    }

    public class QuarantineOrderLineResponseDto
    {
        public int Id { get; set; }
        public int UomId { get; set; }
        public string UomBarcode { get; set; } = string.Empty;
        public decimal BoxQuantity { get; set; }
        public decimal LineQuantity { get; set; }
    }

    public class QuarantineOrderExecuteResultDto
    {
        public int Moved { get; set; }
        public int AlreadyMoved { get; set; }
        public QuarantineOrderResponseDto Order { get; set; } = null!;
    }
}