using neotonic.Models;

namespace neotonic.Helpers
{
    public static class SterilizationStepType
    {
        public const string KeywordEn = "sterilization";
        public const string KeywordAr = "تعقيم";

        public static bool Matches(StepType type) =>
            type.NameEn.Contains(KeywordEn, StringComparison.OrdinalIgnoreCase) ||
            type.NameAr.Contains(KeywordAr, StringComparison.Ordinal);
    }
}