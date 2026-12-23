using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("accepting_order_lines")]
    [Index(nameof(AcceptingOrderId), nameof(UomId), IsUnique = true,
           Name = "ix_accepting_order_lines_order_uom")]
    public class AcceptingOrderLine
    {
        [Key] public int Id { get; set; }

        public int AcceptingOrderId { get; set; }
        [ForeignKey(nameof(AcceptingOrderId))] public AcceptingOrder AcceptingOrder { get; set; } = null!;

        public int UomId { get; set; }
        [ForeignKey(nameof(UomId))] public UOM Uom { get; set; } = null!;

        [Column("quantity", TypeName = "decimal(18,3)")] public decimal Quantity { get; set; }
    }
}