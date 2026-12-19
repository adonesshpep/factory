using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_reports")]
    [Index(nameof(ManufacturingOrderId), Name = "ix_filling_reports_mo")]
    public class FillingReport
    {
        [Key] public int Id { get; set; }

        public int ManufacturingOrderId { get; set; }
        [ForeignKey(nameof(ManufacturingOrderId))] public ManufacturingOrder ManufacturingOrder { get; set; } = null!;

        [Column("remaining_product_weight", TypeName = "decimal(18,3)")]
        public decimal RemainingProductWeight { get; set; }

        [Column("remaining_impurity_weight", TypeName = "decimal(18,3)")]
        public decimal RemainingImpurityWeight { get; set; }

        [Column("remaining_sedimentary_weight", TypeName = "decimal(18,3)")]
        public decimal RemainingSedimentaryWeight { get; set; }

        public int WorkerId { get; set; }
        [ForeignKey(nameof(WorkerId))] public Worker Worker { get; set; } = null!;

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }
        [MaxLength(450)][Column("user_id")] public string UserId { get; set; } = string.Empty;
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<FillingReportLine> Lines { get; set; } = new List<FillingReportLine>();
    }
}