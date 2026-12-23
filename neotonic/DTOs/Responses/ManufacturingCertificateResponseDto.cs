using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class ManufacturingCertificateResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime CreatedAt { get; set; }

        public int ManufacturingOrderId { get; set; }
        public long ManufacturingOrderNumber { get; set; }

        public int SampleId { get; set; }
        public string SampleNumber { get; set; } = string.Empty;
        public SampleTypes SampleType { get; set; }
        public string SampleTypeNameEn { get; set; } = string.Empty;
        public string SampleTypeNameAr { get; set; } = string.Empty;

        public int StepId { get; set; }
        public int StepNumber { get; set; }
        public string StepNameEn { get; set; } = string.Empty;
        public string StepNameAr { get; set; } = string.Empty;

        public int WorkerId { get; set; }
        public int WorkerNumber { get; set; }
        public string WorkerNameEn { get; set; } = string.Empty;
        public string WorkerNameAr { get; set; } = string.Empty;

        public AnalysisResults Result { get; set; }
        public string ResultNameEn { get; set; } = string.Empty;
        public string ResultNameAr { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }     // ← add this

        // Computed: Fields.All(f => f.Match)
        public bool AllMatch { get; set; }

        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public List<ManufacturingCertificateFieldResponseDto> Fields { get; set; } = new();
    }

    public class ManufacturingCertificateFieldResponseDto
    {
        public int Id { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;

        public bool Match { get; set; }
        public string? Unit { get; set; }
        public int DisplayOrder { get; set; }
    }
}