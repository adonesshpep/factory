using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_order_scraps")]
    public class FillingOrderScrap
    {
        [Key] public int Id { get; set; }

        public int FillingOrderId { get; set; }
        [ForeignKey(nameof(FillingOrderId))] public FillingOrder FillingOrder { get; set; } = null!;

        public int FillingMaterialUomId { get; set; }
        [ForeignKey(nameof(FillingMaterialUomId))] public UOM FillingMaterialUom { get; set; } = null!;

        [Column("units")] public int Units { get; set; }

        [MaxLength(1000)][Column("reason")] public string? Reason { get; set; }

        [MaxLength(450)][Column("user_id")] public string UserId { get; set; } = string.Empty;
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}