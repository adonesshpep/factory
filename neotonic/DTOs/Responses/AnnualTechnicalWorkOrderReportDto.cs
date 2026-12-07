namespace neotonic.DTOs.Responses
{
    public class AnnualTechnicalWorkOrderReportDto
    {
        public int Year { get; set; }
        public int TotalCount { get; set; }
        public List<AnnualMonthDto> Months { get; set; } = new();
    }

    public class AnnualMonthDto
    {
        public int Month { get; set; }
        public string MonthNameEn { get; set; } = string.Empty;
        public string MonthNameAr { get; set; } = string.Empty;
        public int TotalCount { get; set; }
        public List<AnnualWeekDto> Weeks { get; set; } = new();
    }

    public class AnnualWeekDto
    {
        public int Week { get; set; }          // 1..4
        public int StartDay { get; set; }      // 1, 8, 15, 22
        public int EndDay { get; set; }        // 7, 14, 21, 28..31
        public int TotalCount { get; set; }
        public List<AnnualWorkOrderItemDto> WorkOrders { get; set; } = new();
    }

    public class AnnualWorkOrderItemDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? CompletedAt { get; set; }

        public int MachineId { get; set; }
        public string MachineNumber { get; set; } = string.Empty;
        public string MachineNameEn { get; set; } = string.Empty;
        public string MachineNameAr { get; set; } = string.Empty;

        public int DepartmentId { get; set; }
        public string DepartmentNameEn { get; set; } = string.Empty;
        public string DepartmentNameAr { get; set; } = string.Empty;

        public Models.JobNatures JobNature { get; set; }
        public string JobNatureNameEn { get; set; } = string.Empty;
        public string JobNatureNameAr { get; set; } = string.Empty;

        public Models.RepairNatures RepairNature { get; set; }
        public string RepairNatureNameEn { get; set; } = string.Empty;
        public string RepairNatureNameAr { get; set; } = string.Empty;

        public Models.FixTypes? FixType { get; set; }
        public string? FixTypeNameEn { get; set; }
        public string? FixTypeNameAr { get; set; }

        public int? TechnicianId { get; set; }
        public string? TechnicianNameEn { get; set; }
        public string? TechnicianNameAr { get; set; }

        public Models.TechnicalWorkOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;
    }
}