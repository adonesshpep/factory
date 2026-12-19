namespace neotonic.DTOs.Responses
{
    public class ReleaseOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }
        public int? ManufacturingOrderId { get; set; }
        public long? ManufacturingOrderNumber { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }
        public TransferOrderResponseDto? TransferOrder { get; set; }
    }
}