using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class MemoOutOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }

        public int InventoryId { get; set; }
        public string InventoryCode { get; set; } = string.Empty;
        public string InventoryNameEn { get; set; } = string.Empty;
        public string InventoryNameAr { get; set; } = string.Empty;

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

        public decimal Quantity { get; set; }

        public MemoOutStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;

        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public TransferOrderResponseDto? TransferOrder { get; set; }
    }
}