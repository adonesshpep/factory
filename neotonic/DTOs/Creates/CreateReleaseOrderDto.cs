using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateReleaseOrderDto
    {
        public long? Number { get; set; }
        public DateTime? OrderDate { get; set; }

        [Required, Range(1, int.MaxValue)] public int MaterialId { get; set; }
        [Required, Range(typeof(decimal), "0", "999999999999999")] public decimal Quantity { get; set; }
        public int ManufacturingOrderId { get; set; }

        [MaxLength(1000)] public string? Notes { get; set; }
    }
}