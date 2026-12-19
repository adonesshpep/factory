using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_report_lines")]
    [Index(nameof(FillingReportId), nameof(FillingMaterialUomId), IsUnique = true,
           Name = "ix_filling_report_lines_report_uom")]
    public class FillingReportLine
    {
        [Key] public int Id { get; set; }

        public int FillingReportId { get; set; }
        [ForeignKey(nameof(FillingReportId))] public FillingReport FillingReport { get; set; } = null!;

        public int FillingMaterialUomId { get; set; }
        [ForeignKey(nameof(FillingMaterialUomId))] public UOM FillingMaterialUom { get; set; } = null!;

        public int? ProductUomId { get; set; }
        [ForeignKey(nameof(ProductUomId))] public UOM? ProductUom { get; set; }

        [Column("product_weight", TypeName = "decimal(18,3)")] public decimal ProductWeight { get; set; }
        [Column("impurity_weight", TypeName = "decimal(18,3)")] public decimal ImpurityWeight { get; set; }
        [Column("sedimentary_weight", TypeName = "decimal(18,3)")] public decimal SedimentaryWeight { get; set; }
    }
}