using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class TechnicalWorkOrderListItemDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }

        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public JobNatures JobNature { get; set; }
        public string JobNatureNameEn { get; set; } = string.Empty;
        public string JobNatureNameAr { get; set; } = string.Empty;

        public RepairNatures RepairNature { get; set; }
        public string RepairNatureNameEn { get; set; } = string.Empty;
        public string RepairNatureNameAr { get; set; } = string.Empty;

        public TechnicalWorkOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;

        public DateTime? ReceivedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public bool IsActive { get; set; }
    }
}