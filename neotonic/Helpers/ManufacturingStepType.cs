// Helpers/ManufacturingStepType.cs — mirrors PreparingStepType / CleaningStepType
using neotonic.Models;

namespace neotonic.Helpers
{
    public static class ManufacturingStepType
    {
        public const string KeywordEn = "manufacturing";
        public const string KeywordAr = "تصنيع";

        public static bool Matches(StepType type) =>
            type.NameEn.Contains(KeywordEn, StringComparison.OrdinalIgnoreCase) ||
            type.NameAr.Contains(KeywordAr, StringComparison.Ordinal);
    }
}