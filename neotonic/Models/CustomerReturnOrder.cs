using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("customer_return_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_customer_return_orders_number")]
    public class CustomerReturnOrder
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("order_date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public int MemoOutId { get; set; }
        [ForeignKey(nameof(MemoOutId))] public MemoOut MemoOut { get; set; } = null!;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }

        [Column("is_active")] public bool IsActive { get; set; } = true;

        public int? TransferOrderId { get; set; }
        [ForeignKey(nameof(TransferOrderId))] public TransferOrder? TransferOrder { get; set; }
    }
}