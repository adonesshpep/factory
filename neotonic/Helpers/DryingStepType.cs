using neotonic.Models;

namespace neotonic.Helpers
{
    public static class DryingStepType
    {
        public const string KeywordEn = "drying";
        public const string KeywordAr = "تجفيف";

        public static bool Matches(StepType type) =>
            type.NameEn.Contains(KeywordEn, StringComparison.OrdinalIgnoreCase) ||
            type.NameAr.Contains(KeywordAr, StringComparison.Ordinal);
    }
}