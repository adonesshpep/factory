using System.ComponentModel.DataAnnotations;
using neotonic.Models;

namespace neotonic.DTOs.Updates
{
    public class SetManufacturingCertificateResultDto
    {
        [Required, EnumDataType(typeof(AnalysisResults))]
        public AnalysisResults? Result { get; set; }

        // Required iff Result == Rejected; must be null/empty otherwise.
        [MaxLength(1000)]
        public string? RejectionReason { get; set; }
    }
}