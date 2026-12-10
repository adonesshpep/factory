using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("manufacturing_order_material_lines")]
    [Index(nameof(ManufacturingOrderId), nameof(MaterialId), IsUnique = true,
           Name = "ix_manufacturing_order_material_lines_order_material")]
    public class ManufacturingOrderMaterialLine
    {
        [Key]
        public int Id { get; set; }

        public int ManufacturingOrderId { get; set; }

        [ForeignKey(nameof(ManufacturingOrderId))]
        public ManufacturingOrder ManufacturingOrder { get; set; } = null!;

        public int MaterialId { get; set; }

        [ForeignKey(nameof(MaterialId))]
        public Material Material { get; set; } = null!;

        [Column("quantity", TypeName = "decimal(18,3)")]
        public decimal Quantity { get; set; }
    }
}