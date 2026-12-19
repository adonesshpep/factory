using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("cold_press_reports")]
    public class ColdPressReport
    {
        [Key] public int Id { get; set; }

        public int ManufacturingOrderId { get; set; }
        [ForeignKey(nameof(ManufacturingOrderId))] public ManufacturingOrder ManufacturingOrder { get; set; } = null!;

    
      
        [Column("temperature", TypeName = "decimal(6,2)")] public decimal Temperature { get; set; }
        [Column("humidity_percentage", TypeName = "decimal(5,2)")] public decimal HumidityPercentage { get; set; }
        [Column("impurity_weight", TypeName = "decimal(18,3)")] public decimal ImpurityWeight { get; set; }
        [Column("sedimentary_weight", TypeName = "decimal(18,3)")] public decimal SedimentaryWeight { get; set; }
        [Column("product_weight", TypeName = "decimal(18,3)")] public decimal ProductWeight { get; set; }

        public int ManufacturingSampleId { get; set; }
        [ForeignKey(nameof(ManufacturingSampleId))] public Sample ManufacturingSample { get; set; } = null!;

        public int SedimentarySampleId { get; set; }
        [ForeignKey(nameof(SedimentarySampleId))] public Sample SedimentarySample { get; set; } = null!;

        public int WorkerId { get; set; }
        [ForeignKey(nameof(WorkerId))] public Worker Worker { get; set; } = null!;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }
        [MaxLength(450)][Column("user_id")] public string UserId { get; set; } = string.Empty;
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}