using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("technical_work_order_spare_parts")]
    public class TechnicalWorkOrderSparePart
    {
        [Key]
        public int Id { get; set; }

        public int TechnicalWorkOrderId { get; set; }
        [ForeignKey(nameof(TechnicalWorkOrderId))]
        public TechnicalWorkOrder TechnicalWorkOrder { get; set; } = null!;

        [Required, MaxLength(200)]
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("serial_number")]
        public string? SerialNumber { get; set; }

        [Column("status")]
        public SparePartStatuses Status { get; set; }

        [MaxLength(1000)]
        [Column("notes")]
        public string? Notes { get; set; }
    }
}