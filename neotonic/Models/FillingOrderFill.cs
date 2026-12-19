using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_order_fills")]
    public class FillingOrderFill
    {
        [Key] public int Id { get; set; }

        public int FillingOrderId { get; set; }
        [ForeignKey(nameof(FillingOrderId))] public FillingOrder FillingOrder { get; set; } = null!;

        public int BigUomId { get; set; }
        [ForeignKey(nameof(BigUomId))] public UOM BigUom { get; set; } = null!;

        public int FillingMaterialUomId { get; set; }
        [ForeignKey(nameof(FillingMaterialUomId))] public UOM FillingMaterialUom { get; set; } = null!;

        [Column("weight_consumed", TypeName = "decimal(18,3)")] public decimal WeightConsumed { get; set; }
        [Column("units_in_pack")] public int UnitsInPack { get; set; }

        public int? OutputUomId { get; set; }
        [ForeignKey(nameof(OutputUomId))] public UOM? OutputUom { get; set; }

        [MaxLength(450)][Column("user_id")] public string UserId { get; set; } = string.Empty;
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}