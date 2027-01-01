using System.ComponentModel;

namespace neotonic.Models.HR
{
    public enum AttendanceStatus
    {
        [Description("حاضر|Present")] Present = 1,
        [Description("غائب|Absent")] Absent = 2,
        [Description("إجازة|Leave")] Leave = 3,
        [Description("إجازة مرضية|Sick Leave")] SickLeave = 4,
        [Description("عطلة|Day Off")] DayOff = 5
    }

    public enum AttendanceSheetStatus
    {
        [Description("مسودة|Draft")] Draft = 1,
        [Description("معتمد|Approved")] Approved = 2
    }
}