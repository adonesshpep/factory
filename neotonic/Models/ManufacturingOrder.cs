using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("manufacturing_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_manufacturing_orders_number")]
    [Index(nameof(Lot), IsUnique = true, Name = "ix_manufacturing_orders_lot")]
    public class ManufacturingOrder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("number")]
        public long Number { get; set; }

        [Column("order_date")]
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Required, MaxLength(200)]
        [Column("department_name")]
        public string DepartmentName { get; set; } = string.Empty;

        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        public Product Product { get; set; } = null!;
        public int? ProtocolId { get; set; }

        [ForeignKey(nameof(ProtocolId))]
        public Protocol? Protocol { get; set; }

        [Required, MaxLength(100)]
        [Column("lot")]
        public string Lot { get; set; } = string.Empty;

        [Column("quantity_to_manufacture", TypeName = "decimal(18,3)")]
        public decimal QuantityToManufacture { get; set; }

        public int FillingMaterialId { get; set; }

        [ForeignKey(nameof(FillingMaterialId))]
        public Material FillingMaterial { get; set; } = null!;

        [Column("filling_material_units")]
        public int FillingMaterialUnits { get; set; }

        [Column("status")]
        public ManufacturingOrderStatuses Status { get; set; } = ManufacturingOrderStatuses.New;
        public FillingReport? FillingReport { get; set; }
        [MaxLength(1000)]
        [Column("notes")]
        public string? Notes { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
        public ColdPressReport? ColdPressReport { get; set; }
        public PressReport? PressReport { get; set; }
        public LayeringReport? LayeringReport { get; set; }
        public FilteringReport? FilteringReport { get; set; }
        public GrindingReport? GrindingReport { get; set; }
        public CompressingReport? CompressingReport { get; set; }
        public ICollection<ReleaseOrder> ReleaseOrders { get; set; } = new List<ReleaseOrder>();
        public ICollection<ManufacturingOrderMaterialLine> MaterialLines { get; set; } = new List<ManufacturingOrderMaterialLine>();
    }
}