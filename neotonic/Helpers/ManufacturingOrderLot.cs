using Microsoft.EntityFrameworkCore;
using neotonic.Models;

namespace neotonic.Helpers
{
    public static class ManufacturingOrderLot
    {
        // Lot = "{Product.LotCode}.{n}" where n = max existing n for that product + 1.
        // The caller must run inside a transaction that already holds an UPDLOCK on
        // manufacturing_orders rows for this product (see controller) so two concurrent
        // creates cannot pick the same n.
        public static async Task<string> AllocateAsync(
            this AppDbContext context, int productId, string lotCode, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(lotCode))
                throw new InvalidOperationException("Lot code is required|رمز التشغيلة مطلوب");

            var prefix = lotCode.Trim();
            var prefixWithDot = prefix + ".";

            // All lots for this product that already match "{prefix}.{n}".
            var existing = await context.ManufacturingOrders
                .Where(o => o.ProductId == productId && o.Lot.StartsWith(prefixWithDot))
                .Select(o => o.Lot)
                .ToListAsync(ct);

            var maxN = 0;
            foreach (var lot in existing)
            {
                var suffix = lot.Substring(prefixWithDot.Length);
                if (int.TryParse(suffix, out var n) && n > maxN)
                    maxN = n;
            }

            return $"{prefix}.{maxN + 1}";
        }
    }
}