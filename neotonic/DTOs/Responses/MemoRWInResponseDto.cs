namespace neotonic.DTOs
{
    public class MemoRWInResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime MemoDate { get; set; }

        public int PurchaseOrderId { get; set; }
        public string PurchaseOrderNumber { get; set; } = string.Empty;

        public int WorkerId { get; set; }
        public int WorkerNumber { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;
        public int? MaterialId { get; set; }
        public string? MaterialNumber { get; set; }
        public string? MaterialNameEn { get; set; }
        public string? MaterialNameAr { get; set; }
        public int? SupplierId { get; set; }
        public string? SupplierNumber { get; set; }
        public string? SupplierNameEn { get; set; }
        public string? SupplierNameAr { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public List<MemoRWDetailResponseDto> Details { get; set; } = new();
    }
}