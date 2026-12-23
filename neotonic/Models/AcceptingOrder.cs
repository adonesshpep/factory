using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("accepting_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_accepting_orders_number")]
    public class AcceptingOrder
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("order_date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int InventoryId { get; set; }
        [ForeignKey(nameof(InventoryId))] public Inventory Inventory { get; set; } = null!;

        [Column("kind")] public UOMKinds Kind { get; set; } = UOMKinds.Material;

        public int? MaterialId { get; set; }
        [ForeignKey(nameof(MaterialId))] public Material? Material { get; set; }

        public int? ProductId { get; set; }
        [ForeignKey(nameof(ProductId))] public Product? Product { get; set; }

        public int? CertificateId { get; set; }
        [ForeignKey(nameof(CertificateId))] public CertificateOfAnalysis? Certificate { get; set; }

        [Column("status")] public AcceptingOrderStatuses Status { get; set; } = AcceptingOrderStatuses.New;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }

        [Column("is_active")] public bool IsActive { get; set; } = true;

        public ICollection<AcceptingOrderLine> Lines { get; set; } = new List<AcceptingOrderLine>();
    }
}