using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("memo_outs")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_memo_outs_number")]
    public class MemoOut
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("order_date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int InventoryId { get; set; }
        [ForeignKey(nameof(InventoryId))] public Inventory Inventory { get; set; } = null!;

        [Column("kind")] public UOMKinds Kind { get; set; } = UOMKinds.Product;

        public int? MaterialId { get; set; }
        [ForeignKey(nameof(MaterialId))] public Material? Material { get; set; }

        public int? ProductId { get; set; }
        [ForeignKey(nameof(ProductId))] public Product? Product { get; set; }

        [Column("quantity", TypeName = "decimal(18,3)")] public decimal Quantity { get; set; }

        [Column("status")] public MemoOutStatuses Status { get; set; } = MemoOutStatuses.New;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }

        [Column("is_active")] public bool IsActive { get; set; } = true;

        public int? TransferOrderId { get; set; }
        [ForeignKey(nameof(TransferOrderId))] public TransferOrder? TransferOrder { get; set; }
    }
}