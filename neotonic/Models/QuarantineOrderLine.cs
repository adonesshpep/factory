using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("quarantine_order_lines")]
    [Index(nameof(QuarantineOrderId), nameof(UomId), IsUnique = true,
           Name = "ix_quarantine_order_lines_order_uom")]
    public class QuarantineOrderLine
    {
        [Key] public int Id { get; set; }

        public int QuarantineOrderId { get; set; }
        [ForeignKey(nameof(QuarantineOrderId))] public QuarantineOrder QuarantineOrder { get; set; } = null!;

        public int UomId { get; set; }
        [ForeignKey(nameof(UomId))] public UOM Uom { get; set; } = null!;

        [Column("quantity", TypeName = "decimal(18,3)")] public decimal Quantity { get; set; }
    }
}