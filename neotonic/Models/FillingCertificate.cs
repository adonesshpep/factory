using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_certificates")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_filling_certificates_number")]
    [Index(nameof(SampleId), Name = "ix_filling_certificates_sample")]
    public class FillingCertificate
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }

        public int SampleId { get; set; }
        [ForeignKey(nameof(SampleId))] public Sample Sample { get; set; } = null!;

        // null = pending; true = match; false = no match
        [Column("match_specifications")] public bool? MatchSpecifications { get; set; }

        [MaxLength(1000)][Column("notes")] public string? Notes { get; set; }
        [Column("is_active")] public bool IsActive { get; set; } = true;
        [MaxLength(450)][Column("user_id")] public string UserId { get; set; } = string.Empty;
        [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}