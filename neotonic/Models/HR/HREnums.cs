using System.ComponentModel;

namespace neotonic.Models.HR
{
    // The numeric value is the score printed on the paper form
    public enum FeedbackScore
    {
        [Description("ضعيف|Weak")] Weak = 2,
        [Description("وسط|Average")] Average = 4,
        [Description("جيد|Good")] Good = 6,
        [Description("جيد جدا|Very Good")] VeryGood = 8,
        [Description("ممتاز|Excellent")] Excellent = 10
    }
    public enum WarningStatus
    {
        [Description("قيد المصادقة|Pending Approval")] Pending = 1,
        [Description("مصادق عليه|Approved")] Approved = 2,
        [Description("مرفوض|Rejected")] Rejected = 3
    }
    public enum ManpowerPlanStatus
    {
        [Description("مسودة|Draft")] Draft = 1,
        [Description("معتمدة|Approved")] Approved = 2
    }
    public enum LeaveRequestStatus
    {
        [Description("بانتظار مدير القسم|Pending Department Manager")] Pending = 1,
        [Description("بانتظار مدير الموارد البشرية|Pending HR Manager")] ManagerApproved = 2,
        [Description("موافق عليها|Approved")] Approved = 3,
        [Description("مرفوضة|Rejected")] Rejected = 4
    }
    public enum ResignationStatus
    {
        [Description("بانتظار مدير الموارد البشرية|Pending HR Manager")] PendingHr = 1,
        [Description("بانتظار المدير العام|Pending General Manager")] PendingGeneralManager = 2,
        [Description("موافق عليها|Approved")] Approved = 3,
        [Description("مرفوضة|Rejected")] Rejected = 4
    }
    public enum MaritalStatus
    {
        [Description("أعزب|Single")] Single = 1,
        [Description("متزوج|Married")] Married = 2
    }

    // Used for foreign languages and for computer proficiency
    public enum SkillLevel
    {
        [Description("ضعيف|Weak")] Weak = 1,
        [Description("وسط|Average")] Average = 2,
        [Description("جيد|Good")] Good = 3,
        [Description("جيد جدا|Very Good")] VeryGood = 4
    }
}