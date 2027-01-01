using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.Responses;
using neotonic.Helpers;
using neotonic.Models;
using neotonic.Services;

namespace neotonic.Controllers
{
    [Route("api/uoms")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class UomsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        private readonly INotificationService _notifications;

        public UomsController(AppDbContext context, IAuditLogService auditLogService, INotificationService notifications)
        {
            _context = context;
            _auditLogService = auditLogService;
            _notifications = notifications;
        }

        // ---------------------------------------------------------------
        // GET /api/uoms/index
        // ---------------------------------------------------------------
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? locationId = null,
            [FromQuery] int? materialId = null,
            [FromQuery] int? productId = null,
            [FromQuery] int? shelfId = null,
            [FromQuery] bool? unShelved = null,
            [FromQuery] UOMKinds? kind = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.UOMs
                .Include(u => u.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Material)
                .Include(u => u.Product)
                .AsQueryable();

            if (locationId.HasValue) query = query.Where(u => u.LocationId == locationId.Value);
            if (materialId.HasValue) query = query.Where(u => u.MaterialId == materialId.Value);
            if (productId.HasValue) query = query.Where(u => u.ProductId == productId.Value);
            if (shelfId.HasValue) query = query.Where(u => u.ShelfId == shelfId.Value);
            if (unShelved == true) query = query.Where(u => u.ShelfId == null);
            if (kind.HasValue) query = query.Where(u => u.Kind == kind.Value);

            var ordered = query.OrderBy(u => u.Id);
            var totalCount = await ordered.CountAsync();
            var boxes = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<UomListItemDto>
            {
                Items = boxes.Select(ToListItem).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }
        [HttpGet("by-barcode/{barcode}")]
        public async Task<IActionResult> GetByBarcode(
    string barcode,
    [FromQuery] UOMKinds? kind = null)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return BadRequest(new { message = "Barcode is required|الباركود مطلوب" });

            var raw = barcode.Trim();

            // Candidate priority:
            //   1. 8-digit padded (the canonical form used by every code path that writes barcodes)
            //   2. 6-digit padded (in case some legacy rows use the shorter form)
            //   3. raw as-is (in case a row was inserted without padding)
            // Deduplicate so an 8-digit input does exactly one lookup.
            var candidates = new List<string>();
            if (raw.Length < 8) candidates.Add(raw.PadLeft(8, '0'));
            if (raw.Length < 6) candidates.Add(raw.PadLeft(6, '0'));
            candidates.Add(raw);
            candidates = candidates.Distinct().ToList();

            // Fetch every possible match (per-kind unique index means a material and a product
            // can share a barcode). Optional kind filter disambiguates.
            var query = _context.UOMs
                .Include(u => u.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Material)
                .Include(u => u.Product)
                .Where(u => candidates.Contains(u.Barcode));

            if (kind.HasValue)
                query = query.Where(u => u.Kind == kind.Value);

            var matched = await query.ToListAsync();

            // If more than one kind matched and no kind filter was provided, prefer Material
            // first — matches historical behavior where "barcode" in the field was almost
            // always a material box. If the caller wants to be sure, they pass `?kind=`.
            // Deterministic order so concurrent requests with the same input see the same result.
            var box = candidates
                .Select(c => matched
                    .Where(b => b.Barcode == c)
                    .OrderBy(b => b.Kind)   // Material (1) before Product (2)
                    .ThenBy(b => b.Id)
                    .FirstOrDefault())
                .FirstOrDefault(b => b is not null);

            if (box is null) return NotFound(new { message = "Box not found|Box غير موجود" });

            // ---- everything below is unchanged from the existing method ----
            var dto = ToBox(box);

            var origin = await _context.GetAsync(box.Id);
            if (origin is not null)
            {
                dto.SupplierId = origin.SupplierId;
                dto.SupplierNumber = origin.SupplierNumber;
                dto.SupplierNameEn = origin.SupplierNameEn;
                dto.SupplierNameAr = origin.SupplierNameAr;
                dto.MemoRWInId = origin.MemoRWInId;
                dto.MemoRWInNumber = origin.MemoRWInNumber;
            }

            var cert = await _context.CertificatesOfAnalysis
                .Where(c => c.Sample.UomId == box.Id && c.IsActive)
                .OrderByDescending(c => c.AnalysisDate).ThenByDescending(c => c.Id)
                .Select(c => new { c.Id, c.Number, c.Result })
                .FirstOrDefaultAsync();

            if (cert is not null)
            {
                var (resultAr, resultEn) = cert.Result.GetBilingualNames();
                dto.ActiveCertificateId = cert.Id;
                dto.ActiveCertificateNumber = cert.Number;
                dto.ActiveCertificateResult = cert.Result;
                dto.ActiveCertificateResultNameEn = resultEn;
                dto.ActiveCertificateResultNameAr = resultAr;
            }
            var fc = await _context.FillingCertificates
    .Where(c => c.Sample.UomId == box.Id && c.IsActive)
    .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
    .Select(c => new { c.Id, c.Number, c.MatchSpecifications })
    .FirstOrDefaultAsync();
            if (fc is not null)
            {
                dto.ActiveFillingCertificateId = fc.Id;
                dto.ActiveFillingCertificateNumber = fc.Number.ToString();
                dto.ActiveFillingCertificateMatchSpecifications = fc.MatchSpecifications;
            }
            return Ok(dto);
        }
        // ---------------------------------------------------------------
        // GET /api/uoms/needs-putaway?locationId=...
        // ---------------------------------------------------------------
        [Authorize(Roles = "Admin, Warehouse, Warehouse Keeper")]
        [HttpGet("needs-putaway")]
        public async Task<IActionResult> NeedsPutAway([FromQuery] int locationId)
        {
            var location = await _context.Locations
                .Include(l => l.Inventory)
                .FirstOrDefaultAsync(l => l.Id == locationId);
            if (location is null) return NotFound(new { message = "Location not found|الموقع غير موجود" });
            if (location.Kind != LocationKinds.Inventory)
                return BadRequest(new { message = "Virtual locations have no shelves|المواقع الافتراضية لا تحتوي على أرفف" });

            var boxes = await _context.UOMs
                .Where(u => u.LocationId == locationId && u.ShelfId == null)
                .Include(u => u.Material)
                .Include(u => u.Product)
                .ToListAsync();

            if (boxes.Count == 0) return Ok(new List<NeedsPutAwayItemDto>());

            var boxIds = boxes.Select(b => b.Id).ToList();

            // Last move per box.
            var lastMovePerBox = (await _context.StockMoves
                    .Where(m => boxIds.Contains(m.UomId))
                    .ToListAsync())
                .GroupBy(m => m.UomId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.MoveDate).ThenByDescending(m => m.Id).First());

            // Collect certificate ids and transfer order ids referenced by those moves.
            var certIds = lastMovePerBox.Values
                .Where(m => m.SourceType == StockMoveSources.CertificateOfAnalysis && m.SourceId.HasValue)
                .Select(m => m.SourceId!.Value).Distinct().ToList();

            var transferIds = lastMovePerBox.Values
                .Where(m => m.SourceType == StockMoveSources.TransferOrder && m.SourceId.HasValue)
                .Select(m => m.SourceId!.Value).Distinct().ToList();

            var certNumbers = await _context.CertificatesOfAnalysis
                .Where(c => certIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Number })
                .ToDictionaryAsync(x => x.Id, x => x.Number);

            // Transfer order numbers are owned by the business orders now (FK on the order side).
            var transferNumbers = new Dictionary<int, string?>();

            if (transferIds.Count > 0)
            {
                var prepNumbers = await _context.PreparingOrders
                    .Where(p => p.TransferOrderId != null && transferIds.Contains(p.TransferOrderId!.Value))
                    .Select(p => new { p.TransferOrderId, p.Number })
                    .ToListAsync();
                foreach (var p in prepNumbers)
                    transferNumbers[p.TransferOrderId!.Value] = p.Number;

                var relNumbers = await _context.ReleaseOrders
                    .Where(r => r.TransferOrderId != null && transferIds.Contains(r.TransferOrderId!.Value))
                    .Select(r => new { r.TransferOrderId, r.Number })
                    .ToListAsync();
                foreach (var r in relNumbers)
                    transferNumbers[r.TransferOrderId!.Value] = r.Number.ToString();
            }

            var items = boxes.Select(box =>
            {
                lastMovePerBox.TryGetValue(box.Id, out var lastMove);

                string reason;
                int? sourceId = null;
                string? sourceNumber = null;

                if (lastMove is null)
                {
                    reason = "No move history";
                }
                else if (lastMove.SourceType == StockMoveSources.CertificateOfAnalysis)
                {
                    reason = "Certificate result moved the box to this zone";
                    sourceId = lastMove.SourceId;
                    sourceNumber = lastMove.SourceId.HasValue ? certNumbers.GetValueOrDefault(lastMove.SourceId.Value) : null;
                }
                else if (lastMove.SourceType == StockMoveSources.TransferOrder)
                {
                    reason = "Transfer order finished here";
                    sourceId = lastMove.SourceId;
                    sourceNumber = lastMove.SourceId.HasValue ? transferNumbers.GetValueOrDefault(lastMove.SourceId.Value) : null;
                }
                else if (lastMove.SourceType == StockMoveSources.None && lastMove.FromLocationId == LocationIds.SupplierReturns)
                {
                    reason = "Received without a shelf";
                }
                else
                {
                    reason = "Moved manually; no shelf";
                }

                return new NeedsPutAwayItemDto
                {
                    UomId = box.Id,
                    Barcode = box.Barcode,
                    Kind = box.Kind,
                    MaterialId = box.MaterialId,
                    MaterialNumber = box.Material?.MaterialNumber,
                    MaterialNameEn = box.Material?.NameEn,
                    MaterialNameAr = box.Material?.NameAr,
                    ProductId = box.ProductId,
                    ProductNumber = box.Product?.ProductNumber,
                    ProductNameEn = box.Product?.NameEn,
                    ProductNameAr = box.Product?.NameAr,
                    Quantity = box.Quantity,
                    LocationId = box.LocationId,
                    Reason = reason,
                    SourceId = sourceId,
                    SourceNumber = sourceNumber
                };
            }).ToList();

            return Ok(items);
        }

        // ---------------------------------------------------------------
        // PUT /api/uoms/{id}/shelf  (put-away)
        // ---------------------------------------------------------------
        [Authorize(Roles = "Admin, Warehouse, Warehouse Keeper")]
        [HttpPut("{id}/shelf")]
        public async Task<IActionResult> PutAway(int id, PutAwayUomDto dto)
        {
            var box = await _context.UOMs
                .Include(u => u.Location)
                .Include(u => u.Shelf)
                .FirstOrDefaultAsync(u => u.Id == id);
            if (box is null) return NotFound(new { message = "Box not found|Box غير موجود" });

            if (box.Location.Kind != LocationKinds.Inventory)
                return BadRequest(new { message = "Virtual locations have no shelves|المواقع الافتراضية لا تحتوي على أرفف" });

            var shelf = await _context.Shelves.FirstOrDefaultAsync(s => s.Id == dto.ShelfId && s.IsActive);
            if (shelf is null) return BadRequest(new { message = "Shelf does not exist or is inactive|الرف غير موجود أو غير نشط" });

            if (shelf.LocationId != box.LocationId)
                return BadRequest(new { message = "Shelf does not belong to the box's location|الرف لا ينتمي إلى موقع الصندوق" });

            if (box.ShelfId == shelf.Id)
                return BadRequest(new { message = "Box is already on that shelf|الصندوق موجود بالفعل على هذا الرف" });

            var oldShelfId = box.ShelfId;

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.StockMoves.Add(new StockMove
                {
                    UomId = box.Id,
                    FromLocationId = box.LocationId,
                    ToLocationId = box.LocationId,
                    FromShelfId = oldShelfId,
                    ToShelfId = shelf.Id,
                    Quantity = box.Quantity,
                    MoveType = StockMoveTypes.Manual,
                    SourceType = StockMoveSources.None,
                    SourceId = null,
                    Reason = "Put away",
                    MoveDate = DateTime.UtcNow,
                    UserId = CurrentUserId()
                });

                box.ShelfId = shelf.Id;
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.BoxNeedsPutAway, box.Id);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            await _auditLogService.LogAsync(
                User,
                "PutAwayUom",
                $"Put away box '{box.Barcode}' (UomId: {box.Id}) on shelf {shelf.LocationId}/{shelf.Number} (from shelf {oldShelfId?.ToString() ?? "none"})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToBoxDto(id));
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";

        private async Task<UomBoxDto> ToBoxDto(int id)
        {
            var box = await _context.UOMs
                .Include(u => u.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Material)
                .Include(u => u.Product)
                .FirstAsync(u => u.Id == id);
            return ToBox(box);
        }

        private static UomBoxDto ToBox(UOM box) => new()
        {
            Id = box.Id,
            Barcode = box.Barcode,
            Number = box.Number,
            Kind = box.Kind,
            MaterialId = box.MaterialId,
            MaterialNumber = box.Material?.MaterialNumber,
            MaterialNameEn = box.Material?.NameEn,
            MaterialNameAr = box.Material?.NameAr,
            ProductId = box.ProductId,
            ProductNumber = box.Product?.ProductNumber,
            ProductNameEn = box.Product?.NameEn,
            ProductNameAr = box.Product?.NameAr,
            Quantity = box.Quantity,
            LocationId = box.LocationId,
            LocationCode = box.Location.Code,
            LocationNameEn = box.Location.NameEn,
            LocationNameAr = box.Location.NameAr,
            InventoryId = box.Location.InventoryId,
            InventoryCode = box.Location.Inventory?.Code,
            Zone = box.Location.Zone,
            ShelfId = box.ShelfId,
            ShelfLabel = ShelfLabel(box.Shelf),
            ParentUomId = box.ParentUomId
        };

        private static UomListItemDto ToListItem(UOM box) => new()
        {
            Id = box.Id,
            Barcode = box.Barcode,
            Kind = box.Kind,
            MaterialId = box.MaterialId,
            MaterialNumber = box.Material?.MaterialNumber,
            MaterialNameEn = box.Material?.NameEn,
            MaterialNameAr = box.Material?.NameAr,
            ProductId = box.ProductId,
            ProductNumber = box.Product?.ProductNumber,
            ProductNameEn = box.Product?.NameEn,
            ProductNameAr = box.Product?.NameAr,
            Quantity = box.Quantity,
            LocationId = box.LocationId,
            LocationCode = box.Location.Code,
            InventoryId = box.Location.InventoryId,
            InventoryCode = box.Location.Inventory?.Code,
            Zone = box.Location.Zone,
            ShelfId = box.ShelfId,
            ShelfLabel = ShelfLabel(box.Shelf)
        };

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