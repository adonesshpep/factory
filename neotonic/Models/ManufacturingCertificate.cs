using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("manufacturing_certificates")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_manufacturing_certificates_number")]
    [Index(nameof(ManufacturingOrderId), Name = "ix_manufacturing_certificates_mo")]
    [Index(nameof(SampleId), Name = "ix_manufacturing_certificates_sample")]
    public class ManufacturingCertificate
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int ManufacturingOrderId { get; set; }
        [ForeignKey(nameof(ManufacturingOrderId))] public ManufacturingOrder ManufacturingOrder { get; set; } = null!;

        public int SampleId { get; set; }
        [ForeignKey(nameof(SampleId))] public Sample Sample { get; set; } = null!;

        // Denormalized from Sample.SampleType for easy filtering
        [Column("sample_type")] public SampleTypes SampleType { get; set; }

        public int StepId { get; set; }
        [ForeignKey(nameof(StepId))] public Step Step { get; set; } = null!;

        public int WorkerId { get; set; }
        [ForeignKey(nameof(WorkerId))] public Worker Worker { get; set; } = null!;

        // Admin-set via dedicated route — starts Pending. Fields freeze once set.
        [Column("result")] public AnalysisResults Result { get; set; } = AnalysisResults.Pending;

        [MaxLength(1000)]
        [Column("rejection_reason")] public string? RejectionReason { get; set; }
        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }
        [Column("is_active")] public bool IsActive { get; set; } = true;

        public ICollection<ManufacturingCertificateField> Fields { get; set; }
            = new List<ManufacturingCertificateField>();
    }
}