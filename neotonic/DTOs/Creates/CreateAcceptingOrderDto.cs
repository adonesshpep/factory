using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateAcceptingOrderDto
    {
        [Range(1, long.MaxValue)] public long? Number { get; set; }
        public DateTime? OrderDate { get; set; }

        [Required, Range(1, int.MaxValue)] public int InventoryId { get; set; }

        [Range(1, int.MaxValue)] public int? CertificateId { get; set; }

        [MaxLength(1000)] public string? Notes { get; set; }

        [Required, MinLength(1)]
        public List<AcceptingOrderLineInputDto> Lines { get; set; } = new();
    }

    public class AcceptingOrderLineInputDto
    {
        [Required, Range(1, int.MaxValue)] public int UomId { get; set; }
        [Required, Range(typeof(decimal), "0.001", "999999999999999")] public decimal Quantity { get; set; }
    }
}