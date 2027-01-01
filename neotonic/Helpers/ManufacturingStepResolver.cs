using Microsoft.EntityFrameworkCore;
using neotonic.Models;

namespace neotonic.Helpers
{
    public static class ManufacturingStepResolver
    {
        /// <summary>
        /// Reads the protocol's steps ordered by OrderIndex, finds the current virtual
        /// location, and returns the next step's virtual location. If the current step is
        /// the last in the protocol, throws (the caller must use FinishFilling).
        /// </summary>
        public static async Task<int> GetNextManufacturingDestinationAsync(
            this AppDbContext context, int protocolId, int currentVLocationId,
            CancellationToken ct = default)
        {
            var locations = await context.ProtocolSteps
                .Where(ps => ps.ProtocolId == protocolId)
                .OrderBy(ps => ps.OrderIndex)
                .Select(ps => ps.Step.VirtualLocationId)
                .ToListAsync(ct);

            if (locations.Count == 0)
                throw new InvalidOperationException("Protocol has no steps|البروتوكول لا يحتوي على خطوات");

            var currentIdx = locations.FindIndex(l => l == currentVLocationId);
            if (currentIdx < 0)
                throw new InvalidOperationException(
                    "Box is not in a step belonging to this protocol|الصندوق ليس في خطوة تنتمي إلى هذا البروتوكول");

            if (currentIdx >= locations.Count - 1)
                throw new InvalidOperationException(
                    "This is the last step of the protocol; use FinishFilling|هذه هي الخطوة الأخيرة من البروتوكول؛ استخدم إنهاء التعبئة (FinishFilling)");

            var next = locations[currentIdx + 1];
            if (next is null)
                throw new InvalidOperationException("Next step has no virtual location|الخطوة التالية لا تحتوي على موقع افتراضي");

            return next.Value;
        }
    }
}