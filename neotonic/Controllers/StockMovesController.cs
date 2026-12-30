using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.Responses;
using neotonic.Helpers;
using neotonic.Models;

namespace neotonic.Controllers
{
    [Route("api/stockmoves")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class StockMovesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StockMovesController(AppDbContext context) => _context = context;

        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? uomId = null,
            [FromQuery] string? uomBarcode = null,
            [FromQuery] int? fromLocationId = null,
            [FromQuery] int? toLocationId = null,
            [FromQuery] StockMoveTypes? moveType = null,
            [FromQuery] StockMoveSources? sourceType = null,
            [FromQuery] int? sourceId = null,
            [FromQuery] string? userId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.StockMoves
                .Include(m => m.Uom)
                .Include(m => m.FromLocation)
                .Include(m => m.ToLocation)
                .Include(m => m.FromShelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(m => m.ToShelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .AsQueryable();

            if (uomId.HasValue) query = query.Where(m => m.UomId == uomId.Value);
            if (!string.IsNullOrWhiteSpace(uomBarcode))
            {
                var b = uomBarcode.Trim();
                query = query.Where(m => m.Uom.Barcode == b);
            }
            if (fromLocationId.HasValue) query = query.Where(m => m.FromLocationId == fromLocationId.Value);
            if (toLocationId.HasValue) query = query.Where(m => m.ToLocationId == toLocationId.Value);
            if (moveType.HasValue) query = query.Where(m => m.MoveType == moveType.Value);
            if (sourceType.HasValue) query = query.Where(m => m.SourceType == sourceType.Value);
            if (sourceId.HasValue) query = query.Where(m => m.SourceId == sourceId.Value);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                var u = userId.Trim();
                query = query.Where(m => m.UserId == u);
            }
            if (fromDate.HasValue) query = query.Where(m => m.MoveDate >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(m => m.MoveDate <= toDate.Value);

            var ordered = query.OrderByDescending(m => m.MoveDate).ThenByDescending(m => m.Id);
            var total = await ordered.CountAsync();
            var moves = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            // Batch-resolve user emails
            var userIds = moves.Select(m => m.UserId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            var emails = userIds.Count == 0
                ? new Dictionary<string, string?>()
                : await _context.Users
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Email })
                    .ToDictionaryAsync(u => u.Id, u => u.Email);

            return Ok(new PagedResultDto<StockMoveResponseDto>
            {
                Items = moves.Select(m => ToDto(m, emails.GetValueOrDefault(m.UserId))).ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var move = await _context.StockMoves
                .Include(m => m.Uom)
                .Include(m => m.FromLocation)
                .Include(m => m.ToLocation)
                .Include(m => m.FromShelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(m => m.ToShelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (move is null) return NotFound(new { message = "Stock move not found|Stock move غير موجود" });

            var email = await _context.Users
                .Where(u => u.Id == move.UserId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync();

            return Ok(ToDto(move, email));
        }

        private static StockMoveResponseDto ToDto(StockMove m, string? userEmail)
        {
            var (moveTypeAr, moveTypeEn) = m.MoveType.GetBilingualNames();
            var (sourceTypeAr, sourceTypeEn) = m.SourceType.GetBilingualNames();

            return new StockMoveResponseDto
            {
                Id = m.Id,
                UomId = m.UomId,
                UomBarcode = m.Uom?.Barcode ?? string.Empty,
                Quantity = m.Quantity,

                FromLocationId = m.FromLocationId,
                FromLocationCode = m.FromLocation?.Code ?? string.Empty,
                FromLocationNameEn = m.FromLocation?.NameEn ?? string.Empty,
                FromLocationNameAr = m.FromLocation?.NameAr ?? string.Empty,

                ToLocationId = m.ToLocationId,
                ToLocationCode = m.ToLocation?.Code ?? string.Empty,
                ToLocationNameEn = m.ToLocation?.NameEn ?? string.Empty,
                ToLocationNameAr = m.ToLocation?.NameAr ?? string.Empty,

                FromShelfId = m.FromShelfId,
                FromShelfLabel = ShelfLabel(m.FromShelf),
                ToShelfId = m.ToShelfId,
                ToShelfLabel = ShelfLabel(m.ToShelf),

                MoveType = m.MoveType,
                MoveTypeNameEn = moveTypeEn,
                MoveTypeNameAr = moveTypeAr,

                SourceType = m.SourceType,
                SourceTypeNameEn = sourceTypeEn,
                SourceTypeNameAr = sourceTypeAr,
                SourceId = m.SourceId,

                Reason = m.Reason,
                MoveDate = m.MoveDate,
                UserId = m.UserId,
                UserEmail = userEmail
            };
        }

        private static string? ShelfLabel(Shelf? shelf)
        {
            if (shelf is null) return null;
            var zoneLetter = shelf.Location.Zone switch
            {
                InventoryZones.Quarantine => "A",
                InventoryZones.Accepted => "B",
                InventoryZones.Rejected => "C",
                _ => "?"
            };
            return $"{shelf.Location.Inventory!.Code}-{zoneLetter}{shelf.Number}";
        }
    }
}