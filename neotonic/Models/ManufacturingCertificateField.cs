using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("manufacturing_certificate_fields")]
    [Index(nameof(ManufacturingCertificateId), Name = "ix_manufacturing_certificate_fields_cert")]
    public class ManufacturingCertificateField
    {
        [Key] public int Id { get; set; }

        public int ManufacturingCertificateId { get; set; }
        [ForeignKey(nameof(ManufacturingCertificateId))]
        public ManufacturingCertificate ManufacturingCertificate { get; set; } = null!;

        [Required, MaxLength(100)][Column("name_en")] public string NameEn { get; set; } = string.Empty;
        [Required, MaxLength(100)][Column("name_ar")] public string NameAr { get; set; } = string.Empty;
        [Required, MaxLength(500)][Column("description")] public string Description { get; set; } = string.Empty;
        [Required, MaxLength(200)][Column("result")] public string Result { get; set; } = string.Empty;
        [Column("match")] public bool Match { get; set; }
        [MaxLength(50)][Column("unit")] public string? Unit { get; set; }
        [Column("display_order")] public int DisplayOrder { get; set; }
    }
}