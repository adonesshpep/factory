using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("quarantine_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_quarantine_orders_number")]
    public class QuarantineOrder
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("order_date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int InventoryId { get; set; }
        [ForeignKey(nameof(InventoryId))] public Inventory Inventory { get; set; } = null!;

        [Column("source_zone")] public InventoryZones SourceZone { get; set; }

        [Column("kind")] public UOMKinds Kind { get; set; } = UOMKinds.Material;

        public int? MaterialId { get; set; }
        [ForeignKey(nameof(MaterialId))] public Material? Material { get; set; }

        public int? ProductId { get; set; }
        [ForeignKey(nameof(ProductId))] public Product? Product { get; set; }

        public int? CertificateId { get; set; }
        [ForeignKey(nameof(CertificateId))] public CertificateOfAnalysis? Certificate { get; set; }

        [Column("status")] public QuarantineOrderStatuses Status { get; set; } = QuarantineOrderStatuses.New;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }
        [Column("is_active")] public bool IsActive { get; set; } = true;

        public ICollection<QuarantineOrderLine> Lines { get; set; } = new List<QuarantineOrderLine>();
    }
}