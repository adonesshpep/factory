using neotonic.Models;

namespace neotonic.Helpers
{
    public static class ByproductMaterials
    {
        /// <summary>
        /// Returns an error message if the product cannot accept the given impurity/sedimentary
        /// weights because no byproduct material is configured on it. Returns null if valid.
        /// </summary>
        public static string? Validate(Product product, decimal impurityWeight, decimal sedimentaryWeight)
        {
            if (impurityWeight > 0 && product.ImpurityMaterialId is null)
                return "Product has no impurity material configured; impurity weight must be zero|المنتج لا يحتوي على مادة شوائب مُعدة؛ يجب أن يكون وزن الشوائب صفراً";

            if (sedimentaryWeight > 0 && product.SedimentaryMaterialId is null)
                return "Product has no sedimentary material configured; sedimentary weight must be zero|المنتج لا يحتوي على مادة رواسب مُعدة؛ يجب أن يكون وزن الرواسب صفراً";

            return null;
        }
    }
}