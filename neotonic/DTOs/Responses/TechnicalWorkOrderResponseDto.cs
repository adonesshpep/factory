using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class TechnicalWorkOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }

        public int DepartmentId { get; set; }
        public string DepartmentNumber { get; set; } = string.Empty;
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public JobNatures JobNature { get; set; }
        public string JobNatureNameEn { get; set; } = string.Empty;
        public string JobNatureNameAr { get; set; } = string.Empty;

        public RepairNatures RepairNature { get; set; }
        public string RepairNatureNameEn { get; set; } = string.Empty;
        public string RepairNatureNameAr { get; set; } = string.Empty;

        public string RequiredJob { get; set; } = string.Empty;

        public TechnicalWorkOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;

        // step 2
        public DateTime? ReceivedAt { get; set; }
        public int? EstimatedPeriodHours { get; set; }

        // step 3
        public int? MachineId { get; set; }
        public string? MachineNumber { get; set; }
        public string? MachineNameEn { get; set; }
        public string? MachineNameAr { get; set; }

        public FixTypes? FixType { get; set; }
        public string? FixTypeNameEn { get; set; }
        public string? FixTypeNameAr { get; set; }

        public int? TechnicianId { get; set; }
        public int? TechnicianNumber { get; set; }
        public string? TechnicianNameEn { get; set; }
        public string? TechnicianNameAr { get; set; }

        public string? RepairNotes { get; set; }
        public DateTime? CompletedAt { get; set; }

        public List<SparePartResponseDto> SpareParts { get; set; } = new();

        public bool IsActive { get; set; }
    }
}