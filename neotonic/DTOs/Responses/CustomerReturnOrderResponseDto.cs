namespace neotonic.DTOs.Responses
{
    public class CustomerReturnOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }

        public int MemoOutId { get; set; }
        public long MemoOutNumber { get; set; }

        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public TransferOrderResponseDto? TransferOrder { get; set; }
    }
}