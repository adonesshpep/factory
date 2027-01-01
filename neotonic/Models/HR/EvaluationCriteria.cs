namespace neotonic.Models.HR
{
    public record EvaluationCriterion(int Number, string TextAr, string TextEn);

    // Criteria of form HR/S08/F08 (issue 01, 1/6/2025)
    public static class EvaluationCriteria
    {
        public const int MinScore = 1;
        public const int MaxScore = 10;

        public static readonly IReadOnlyList<EvaluationCriterion> All = new List<EvaluationCriterion>
        {
            new(1,  "الولاء لشركة تونك نيو",
                    "Loyalty to NeoTonic"),
            new(2,  "الالتزام بنظام الدوام في الشركة",
                    "Compliance with the company's working-hours system"),
            new(3,  "الالتزام بتطبيق تعليمات الرئيس المباشر الخاصة بالعمل",
                    "Following the direct supervisor's work instructions"),
            new(4,  "السلوك الأخلاقي بالعمل",
                    "Ethical behavior at work"),
            new(5,  "طريقة تأدية عمله بشكل نوعي",
                    "Quality of the way the work is performed"),
            new(6,  "تقديم أفكار جديدة تساهم في تطوير العمل وزيادة الإنتاج",
                    "Offering new ideas that help improve the work and increase production"),
            new(7,  "تقبل النقد البناء",
                    "Accepting constructive criticism"),
            new(8,  "مهارات التواصل والانسجام مع فريق العمل",
                    "Communication skills and harmony with the team"),
            new(9,  "القدرة على تحمل ضغط العمل ومتطلباته لإنجاز المهام المطلوبة",
                    "Ability to handle work pressure and demands to complete the required tasks"),
            new(10, "الترتيب والتنظيم أثناء أداء العمل",
                    "Order and organization while performing the work")
        };
    }
}