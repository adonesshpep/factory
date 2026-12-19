using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("release_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_release_orders_number")]
    [Index(nameof(TransferOrderId), IsUnique = true, Name = "ix_release_orders_transfer_order")]
    public class ReleaseOrder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("number")]
        public long Number { get; set; }

        [Column("order_date")]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int? ManufacturingOrderId { get; set; }

        [ForeignKey(nameof(ManufacturingOrderId))]
        public ManufacturingOrder? ManufacturingOrder { get; set; }

        public int? FillingOrderId { get; set; }

        [ForeignKey(nameof(FillingOrderId))]
        public FillingOrder? FillingOrder { get; set; }

        [MaxLength(1000)]
        [Column("notes")]
        public string? Notes { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public int? TransferOrderId { get; set; }

        [ForeignKey(nameof(TransferOrderId))]
        public TransferOrder? TransferOrder { get; set; }
    }
}