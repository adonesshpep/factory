using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.Models;

namespace neotonic.Controllers
{
    [Route("api/numbering")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class NumberingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public NumberingController(AppDbContext context)
        {
            _context = context;
        }

        // GET /api/numbering/next?entity=ManufacturingOrder
        // Returns { entity, nextNumber, isString }.
        //   - long-typed entities → nextNumber is a JSON number (long)
        //   - string-typed entities → nextNumber is a JSON string
        // Computation: max(existing) + 1 across the entity's Number column.
        // String entities: non-numeric values are ignored when computing max;
        // if nothing is numeric, returns "1". No prefix, no zero-padding.
        // Race: two concurrent calls may return the same number; the second
        // submit will hit the unique index and return 409 — the front retries.
        [HttpGet("next")]
        public async Task<IActionResult> Next([FromQuery] NumberingEntities? entity)
        {
            if (entity is null)
                return BadRequest(new { message = "entity is required|الكيان مطلوب" });

            object? next = entity.Value switch
            {
                // ---- long-typed entities ----
                NumberingEntities.ManufacturingOrder =>
                    (await _context.ManufacturingOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.FillingOrder =>
                    (await _context.FillingOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.ReleaseOrder =>
                    (await _context.ReleaseOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.AcceptingOrder =>
                    (await _context.AcceptingOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.QuarantineOrder =>
                    (await _context.QuarantineOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.MemoOut =>
                    (await _context.MemoOuts.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.MemoRWIn =>
                    (await _context.MemoRWIns.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.TechnicalWorkOrder =>
                    (await _context.TechnicalWorkOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.ManufacturingCertificate =>
                    (await _context.ManufacturingCertificates.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,
                NumberingEntities.CustomerReturnOrder =>
                    (await _context.CustomerReturnOrders.Select(x => (long?)x.Number).MaxAsync() ?? 0L) + 1,

                // ---- string-typed entities ----
                NumberingEntities.PreparingOrder =>
                    await NextStringAsync(_context.PreparingOrders.Select(x => x.Number)),
                NumberingEntities.ScrapOrder =>
                    await NextStringAsync(_context.ScrapOrders.Select(x => x.Number)),
                NumberingEntities.SupplierReturnOrder =>
                    await NextStringAsync(_context.SupplierReturnOrders.Select(x => x.Number)),
                NumberingEntities.AnnualPlan =>
                    await NextStringAsync(_context.AnnualPlans.Select(x => x.Number)),
                NumberingEntities.RFQ =>
                    await NextStringAsync(_context.RFQs.Select(x => x.Number)),
                NumberingEntities.SampleManufacturing =>
                    await NextPerTypeSampleAsync(SampleTypes.Manufacturing),
                NumberingEntities.SampleSedimentary =>
                    await NextPerTypeSampleAsync(SampleTypes.Sedimentary),
                NumberingEntities.ContractReview =>
                    await NextStringAsync(_context.ContractReviews.Select(x => x.Number)),
                NumberingEntities.PurchaseOrder =>
                    await NextStringAsync(_context.PurchaseOrders.Select(x => x.Number)),
                NumberingEntities.CertificateOfAnalysis =>
                    await NextStringAsync(_context.CertificatesOfAnalysis.Select(x => x.Number)),
                NumberingEntities.ScaleEqualization =>
                    await NextStringAsync(_context.ScaleEqualizations.Select(x => x.Number)),
                NumberingEntities.CleaningRequest =>
                    await NextStringAsync(_context.CleaningRequests.Select(x => x.Number)),
                NumberingEntities.SampleSupplier =>
                    await NextStringAsync(_context.Samples
                        .Where(s => s.SampleType == SampleTypes.Supplier)
                        .Select(s => s.Number)),


                _ => null
            };

            if (next is null)
                return BadRequest(new { message = $"Unsupported entity: {entity.Value}|كيان غير مدعوم: {entity.Value}" });

            return Ok(new
            {
                entity = entity.Value.ToString(),
                nextNumber = next,
                isString = next is string
            });
        }

        private static async Task<string> NextStringAsync(IQueryable<string> numbers)
        {
            var list = await numbers.ToListAsync();
            long max = 0L;
            foreach (var n in list)
            {
                if (!string.IsNullOrWhiteSpace(n) && long.TryParse(n.Trim(), out var v) && v > max)
                    max = v;
            }
            return (max + 1).ToString();
        }
        private async Task<string> NextPerTypeSampleAsync(SampleTypes sampleType)
        {
            var existing = await _context.Samples
                .Where(s => s.SampleType == sampleType)
                .Select(s => s.Number)
                .ToListAsync();

            var max = -1;   // so the first one is "0"
            foreach (var n in existing)
                if (int.TryParse(n, out var v) && v > max) max = v;

            return (max + 1).ToString();
        }
    }
}