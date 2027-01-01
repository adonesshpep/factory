using System.ComponentModel;

namespace neotonic.Models.HR
{
    public enum EvaluationType
    {
        [Description("3 أشهر|3 Months")] ThreeMonths = 1,
        [Description("سنة|Yearly")] Yearly = 2
    }

    // Band of a single criterion (8-10 / 5-7 / 1-4)
    public enum CriterionRating
    {
        [Description("ضعيف|Weak")] Weak = 1,
        [Description("وسط|Average")] Average = 2,
        [Description("جيد|Good")] Good = 3
    }

    // Final result band (91-100 / 71-90 / 41-70 / 10-40)
    public enum EvaluationResult
    {
        [Description("غير مقبول|Unacceptable")] Unacceptable = 1,
        [Description("وسط|Average")] Average = 2,
        [Description("جيد|Good")] Good = 3,
        [Description("ممتاز|Excellent")] Excellent = 4
    }
}