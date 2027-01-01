using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.Creates;
using neotonic.DTOs.Responses;
using neotonic.DTOs.Updates;
using neotonic.Helpers;
using neotonic.Models;
using neotonic.Services;

namespace neotonic.Controllers
{
    [Route("api/quarantineorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class QuarantineOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public QuarantineOrdersController(AppDbContext context, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _notifications = notifications;
        }

        // ============================================================
        // CREATE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, QA, Quality Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateQuarantineOrderDto dto)
        {
            var inv = await _context.Inventories
                .FirstOrDefaultAsync(i => i.Id == dto.InventoryId && i.IsActive);
            if (inv is null)
                return BadRequest(new { message = "Inventory does not exist or is inactive|المخزون غير موجود أو غير نشط" });

            var sourceZone = dto.SourceZone!.Value;
            if (sourceZone == InventoryZones.Quarantine)
                return BadRequest(new { message = "Source zone must be Accepted or Rejected|يجب أن تكون منطقة المصدر مقبول أو مرفوض" });

            var sourceLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == inv.Id && l.Zone == sourceZone && l.IsActive);
            if (sourceLoc is null)
                return BadRequest(new { message = "Inventory has no such source zone|المخزون لا يحتوي على منطقة المصدر هذه" });

            var qLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == inv.Id && l.Zone == InventoryZones.Quarantine && l.IsActive);
            if (qLoc is null)
                return BadRequest(new { message = "Inventory has no quarantine zone|المخزون لا يحتوي على منطقة حجر" });

            var uomIds = dto.Lines.Select(l => l.UomId).ToList();
            if (uomIds.Distinct().Count() != uomIds.Count)
                return BadRequest(new { message = "Duplicate UOM in lines|وحدة قياس مكررة في السطور" });

            var boxes = await _context.UOMs
                .Where(u => uomIds.Contains(u.Id))
                .ToListAsync();
            if (boxes.Count != uomIds.Count)
                return BadRequest(new { message = "One or more UOMs do not exist|وحدة قياس واحدة أو أكثر غير موجودة" });

            foreach (var line in dto.Lines)
            {
                var box = boxes.First(b => b.Id == line.UomId);
                if (box.LocationId != sourceLoc.Id)
                    return BadRequest(new { message = $"Box {box.Barcode} is not in {inv.NameEn}'s {sourceZone} zone|الصندوق {box.Barcode} ليس في منطقة {sourceZone} الخاصة بـ {inv.NameEn}" });
                if (box.Quantity <= 0)
                    return BadRequest(new { message = $"Box {box.Barcode} has zero quantity|الصندوق {box.Barcode} كميته صفر" });
                if (line.Quantity > box.Quantity)
                    return BadRequest(new { message = $"Line quantity exceeds box quantity for {box.Barcode}|كمية السطر تتجاوز كمية الصندوق {box.Barcode}" });
            }

            // Homogeneity
            var kinds = boxes.Select(b => b.Kind).Distinct().ToList();
            if (kinds.Count > 1)
                return BadRequest(new { message = "All boxes must be the same kind (material or product)|يجب أن تكون جميع الصناديق من نفس النوع (مادة أو منتج)" });
            var kind = kinds[0];
            int? materialId = null;
            int? productId = null;
            if (kind == UOMKinds.Material)
            {
                var mids = boxes.Select(b => b.MaterialId).Distinct().ToList();
                if (mids.Count != 1 || mids[0] is null)
                    return BadRequest(new { message = "All boxes must be of the same material|يجب أن تكون جميع الصناديق من نفس المادة" });
                materialId = mids[0];
            }
            else
            {
                var pids = boxes.Select(b => b.ProductId).Distinct().ToList();
                if (pids.Count != 1 || pids[0] is null)
                    return BadRequest(new { message = "All boxes must be of the same product|يجب أن تكون جميع الصناديق من نفس المنتج" });
                productId = pids[0];
            }

            // Certificate validation (same rules as accepting)
            if (dto.CertificateId.HasValue)
            {
                var certError = await ValidateCertificateAsync(dto.CertificateId.Value, kind, uomIds);
                if (certError is not null) return BadRequest(new { message = certError });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = new QuarantineOrder
                {
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    InventoryId = inv.Id,
                    SourceZone = sourceZone,
                    Kind = kind,
                    MaterialId = materialId,
                    ProductId = productId,
                    CertificateId = dto.CertificateId,
                    Status = QuarantineOrderStatuses.New,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    Lines = dto.Lines.Select(l => new QuarantineOrderLine
                    {
                        UomId = l.UomId,
                        Quantity = l.Quantity
                    }).ToList()
                };
                if (dto.Number.HasValue) order.Number = dto.Number.Value;

                _context.QuarantineOrders.Add(order);
                await _context.SaveChangesAsync();
                await _notifications.CloseRejectedCertificateTasksForBoxesAsync(uomIds);
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateQuarantineOrder",
                    $"Created quarantine order '{order.Number}' (Id: {order.Id}, Inventory: {inv.Code}, From: {sourceZone})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A quarantine order with this number already exists|أمر حجر بهذا الرقم موجود بالفعل" });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // MARK DONE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, QA, Quality Manager")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.QuarantineOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });
            if (order.Status != QuarantineOrderStatuses.New)
                return Conflict(new { message = "Only New quarantine orders can be marked as Done|يمكن تعليم أوامر الحجر الجديدة كمكتملة فقط" });

            order.Status = QuarantineOrderStatuses.Done;

            await _notifications.NotifyRolesAsync(
                new[] { "Warehouse", "Warehouse Keeper" },
                $"Quarantine order {order.Number} is Done; execute it to move boxes to Quarantine|أمر الحجر {order.Number} مكتمل؛ قم بتنفيذه لنقل الصناديق إلى الحجر",
                NotificationRelatedTypes.QuarantineOrderDone,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "MarkQuarantineOrderDone",
                $"Marked quarantine order '{order.Number}' Done (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // EXECUTE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, QA, Quality Manager, Warehouse, Warehouse Keeper")]
        [HttpPut("{id}/execute")]
        public async Task<IActionResult> Execute(int id, ExecuteQuarantineOrderDto dto)
        {
            var order = await _context.QuarantineOrders
                .Include(o => o.Lines).ThenInclude(l => l.Uom)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });
            if (order.Status != QuarantineOrderStatuses.Done)
                return Conflict(new { message = "Only Done quarantine orders can be executed|يمكن تنفيذ أوامر الحجر المكتملة فقط" });

            var scanned = dto.ScannedUomIds.Distinct().ToList();
            var lineUoms = order.Lines.Select(l => l.UomId).ToList();
            var missing = lineUoms.Except(scanned).ToList();
            var extra = scanned.Except(lineUoms).ToList();
            if (missing.Count > 0 || extra.Count > 0)
                return BadRequest(new
                {
                    message = "Scanned UOMs do not match the order's UOMs exactly|وحدات القياس الممسوحة لا تطابق وحدات قياس الأمر تماماً",
                    missing = missing,
                    extra = extra
                });

            var sourceLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == order.InventoryId && l.Zone == order.SourceZone);
            var qLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == order.InventoryId && l.Zone == InventoryZones.Quarantine);
            if (sourceLoc is null || qLoc is null)
                return Conflict(new { message = "Inventory is missing a source or quarantine zone|المخزون يفتقد منطقة مصدر أو منطقة حجر" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                int moved = 0, alreadyMoved = 0;
                var userId = CurrentUserId();
                var now = DateTime.UtcNow;

                foreach (var line in order.Lines)
                {
                    var box = line.Uom;

                    if (box.LocationId != sourceLoc.Id)
                    {
                        alreadyMoved++;
                        continue;
                    }

                    var fromLocationId = box.LocationId;
                    var fromShelfId = box.ShelfId;

                    if (line.Quantity == box.Quantity)
                    {
                        box.LocationId = qLoc.Id;
                        box.ShelfId = null;

                        await _notifications.NotifyRolesAsync(
                            new[] { "Warehouse", "Warehouse Keeper" },
                            $"Box {box.Barcode} moved to {qLoc.NameEn}; put it away|تم نقل الصندوق {box.Barcode} إلى {qLoc.NameAr}؛ قم بوضعه على الرف",
                            NotificationRelatedTypes.BoxNeedsPutAway,
                            relatedId: box.Id,
                            type: NotificationKinds.Action);

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLocationId,
                            ToLocationId = qLoc.Id,
                            FromShelfId = fromShelfId,
                            ToShelfId = null,
                            Quantity = box.Quantity,
                            MoveType = StockMoveTypes.Move,
                            SourceType = StockMoveSources.QuarantineOrder,
                            SourceId = order.Id,
                            Reason = $"Quarantine order '{order.Number}' executed",
                            MoveDate = now,
                            UserId = userId
                        });
                    }
                    else
                    {
                        var nextNumber = (await _context.UOMs
                            .Where(u => u.Kind == box.Kind)
                            .Select(u => (long?)u.Number)
                            .MaxAsync() ?? 0L) + 1;
                        var child = new UOM
                        {
                            Barcode = nextNumber.ToString("D8"),
                            Number = nextNumber,
                            Kind = box.Kind,
                            MaterialId = box.MaterialId,
                            ProductId = box.ProductId,
                            Lot = box.Lot,
                            Quantity = line.Quantity,
                            LocationId = qLoc.Id,
                            ShelfId = null,
                            ParentUomId = box.Id
                        };
                        _context.UOMs.Add(child);
                        await _context.SaveChangesAsync();

                        box.Quantity -= line.Quantity;

                        await _notifications.NotifyRolesAsync(
                            new[] { "Warehouse", "Warehouse Keeper" },
                            $"Box {child.Barcode} moved to {qLoc.NameEn}; put it away|تم نقل الصندوق {child.Barcode} إلى {qLoc.NameAr}؛ قم بوضعه على الرف",
                            NotificationRelatedTypes.BoxNeedsPutAway,
                            relatedId: child.Id,
                            type: NotificationKinds.Action);

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = child.Id,
                            FromLocationId = fromLocationId,
                            ToLocationId = qLoc.Id,
                            FromShelfId = fromShelfId,
                            ToShelfId = null,
                            Quantity = child.Quantity,
                            MoveType = StockMoveTypes.Split,
                            SourceType = StockMoveSources.QuarantineOrder,
                            SourceId = order.Id,
                            Reason = $"Quarantine order '{order.Number}' executed (partial)",
                            MoveDate = now,
                            UserId = userId
                        });
                    }

                    moved++;
                }

                order.Status = QuarantineOrderStatuses.Executed;
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.QuarantineOrderDone, order.Id);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "ExecuteQuarantineOrder",
                    $"Executed quarantine order '{order.Number}' (Id: {order.Id}, moved: {moved}, already moved: {alreadyMoved})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                var response = await ToResponseDto(order.Id);
                return Ok(new QuarantineOrderExecuteResultDto
                {
                    Moved = moved,
                    AlreadyMoved = alreadyMoved,
                    Order = response
                });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // UPDATE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, QA, Quality Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateQuarantineOrderDto dto)
        {
            var order = await _context.QuarantineOrders
                .Include(o => o.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });
            if (order.Status != QuarantineOrderStatuses.New)
                return Conflict(new { message = "Only New quarantine orders can be edited|يمكن تعديل أوامر الحجر الجديدة فقط" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            int newInventoryId = dto.InventoryId ?? order.InventoryId;
            InventoryZones newSourceZone = dto.SourceZone ?? order.SourceZone;

            if (newSourceZone == InventoryZones.Quarantine)
                return BadRequest(new { message = "Source zone must be Accepted or Rejected|يجب أن تكون منطقة المصدر مقبول أو مرفوض" });

            List<QuarantineOrderLineInputDto> newLines;
            List<int> newLineUomIds;

            if (dto.Lines is not null)
            {
                newLines = dto.Lines;
                newLineUomIds = newLines.Select(l => l.UomId).ToList();
                if (newLineUomIds.Distinct().Count() != newLineUomIds.Count)
                    return BadRequest(new { message = "Duplicate UOM in lines|وحدة قياس مكررة في السطور" });
            }
            else
            {
                newLines = order.Lines.Select(l => new QuarantineOrderLineInputDto
                {
                    UomId = l.UomId,
                    Quantity = l.Quantity
                }).ToList();
                newLineUomIds = newLines.Select(l => l.UomId).ToList();
            }

            if (dto.InventoryId.HasValue || dto.SourceZone.HasValue || dto.Lines is not null)
            {
                var inv = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.Id == newInventoryId && i.IsActive);
                if (inv is null) return BadRequest(new { message = "Inventory does not exist or is inactive|المخزون غير موجود أو غير نشط" });

                var sourceLoc = await _context.Locations
                    .FirstOrDefaultAsync(l => l.InventoryId == inv.Id && l.Zone == newSourceZone);
                if (sourceLoc is null) return BadRequest(new { message = "Inventory has no such source zone|المخزون لا يحتوي على منطقة المصدر هذه" });

                var boxes = await _context.UOMs
                    .Where(u => newLineUomIds.Contains(u.Id))
                    .ToListAsync();
                if (boxes.Count != newLineUomIds.Count)
                    return BadRequest(new { message = "One or more UOMs do not exist|وحدة قياس واحدة أو أكثر غير موجودة" });

                foreach (var line in newLines)
                {
                    var box = boxes.First(b => b.Id == line.UomId);
                    if (box.LocationId != sourceLoc.Id)
                        return BadRequest(new { message = $"Box {box.Barcode} is not in {inv.NameEn}'s {newSourceZone} zone|الصندوق {box.Barcode} ليس في منطقة {newSourceZone} الخاصة بـ {inv.NameEn}" });
                    if (box.Quantity <= 0)
                        return BadRequest(new { message = $"Box {box.Barcode} has zero quantity|الصندوق {box.Barcode} كميته صفر" });
                    if (line.Quantity > box.Quantity)
                        return BadRequest(new { message = $"Line quantity exceeds box quantity for {box.Barcode}|كمية السطر تتجاوز كمية الصندوق {box.Barcode}" });
                }

                var kinds = boxes.Select(b => b.Kind).Distinct().ToList();
                if (kinds.Count > 1)
                    return BadRequest(new { message = "All boxes must be the same kind|يجب أن تكون جميع الصناديق من نفس النوع" });
                var kind = kinds[0];
                order.Kind = kind;
                if (kind == UOMKinds.Material)
                {
                    var mids = boxes.Select(b => b.MaterialId).Distinct().ToList();
                    if (mids.Count != 1 || mids[0] is null)
                        return BadRequest(new { message = "All boxes must be of the same material|يجب أن تكون جميع الصناديق من نفس المادة" });
                    order.MaterialId = mids[0];
                    order.ProductId = null;
                }
                else
                {
                    var pids = boxes.Select(b => b.ProductId).Distinct().ToList();
                    if (pids.Count != 1 || pids[0] is null)
                        return BadRequest(new { message = "All boxes must be of the same product|يجب أن تكون جميع الصناديق من نفس المنتج" });
                    order.ProductId = pids[0];
                    order.MaterialId = null;
                }

                order.InventoryId = inv.Id;
                order.SourceZone = newSourceZone;
            }

            if (dto.ClearCertificate)
                order.CertificateId = null;
            else if (dto.CertificateId.HasValue)
            {
                var certError = await ValidateCertificateAsync(dto.CertificateId.Value, order.Kind, newLineUomIds);
                if (certError is not null) return BadRequest(new { message = certError });
                order.CertificateId = dto.CertificateId.Value;
            }

            if (dto.Lines is not null)
            {
                _context.QuarantineOrderLines.RemoveRange(order.Lines);
                _context.QuarantineOrderLines.AddRange(dto.Lines.Select(l => new QuarantineOrderLine
                {
                    QuarantineOrderId = order.Id,
                    UomId = l.UomId,
                    Quantity = l.Quantity
                }));
            }

            await _context.SaveChangesAsync();
            if (dto.Lines is not null)
                await _notifications.CloseRejectedCertificateTasksForBoxesAsync(newLineUomIds);

            await _audit.LogAsync(User, "UpdateQuarantineOrder",
                $"Updated quarantine order (Id: {order.Id}, Number: {order.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // READ
        // ============================================================
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] QuarantineOrderStatuses? status = null,
            [FromQuery] int? inventoryId = null,
            [FromQuery] InventoryZones? sourceZone = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.QuarantineOrders
                .Include(o => o.Inventory)
                .Include(o => o.Material)
                .Include(o => o.Product)
                .Include(o => o.Certificate)
                .Include(o => o.Lines).ThenInclude(l => l.Uom)
                .AsQueryable();

            if (status.HasValue) query = query.Where(o => o.Status == status.Value);
            if (inventoryId.HasValue) query = query.Where(o => o.InventoryId == inventoryId.Value);
            if (sourceZone.HasValue) query = query.Where(o => o.SourceZone == sourceZone.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var total = await ordered.CountAsync();
            var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<QuarantineOrderResponseDto>
            {
                Items = items.Select(ToDto).ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.QuarantineOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var order = await _context.QuarantineOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateQuarantineOrder" : "DeactivateQuarantineOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} quarantine order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Quarantine order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر الحجر {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.QuarantineOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Quarantine order not found|أمر الحجر غير موجود" });
            if (order.Status != QuarantineOrderStatuses.New)
                return Conflict(new { message = "Only New quarantine orders can be deleted|يمكن حذف أوامر الحجر الجديدة فقط" });

            _context.QuarantineOrders.Remove(order);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                return Conflict(await _context.GetDeleteConflictsAsync(order));
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.QuarantineOrderDone, id);

            await _audit.LogAsync(User, "DeleteQuarantineOrder",
                $"Deleted quarantine order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Quarantine order deleted successfully|تم حذف أمر الحجر بنجاح" });
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";

        private async Task<string?> ValidateCertificateAsync(int certificateId, UOMKinds kind, List<int> lineUomIds)
        {
            var cert = await _context.CertificatesOfAnalysis
                .Include(c => c.Sample)
                .FirstOrDefaultAsync(c => c.Id == certificateId);
            if (cert is null || !cert.IsActive)
                return "Certificate does not exist or is inactive";

            if (kind == UOMKinds.Material)
            {
                var sampleUomId = cert.Sample?.UomId;
                if (sampleUomId is null || !lineUomIds.Contains(sampleUomId.Value))
                    return "Certificate's sample does not belong to any of the order's boxes";
            }
            return null;
        }

        private async Task<QuarantineOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.QuarantineOrders
                .Include(o => o.Inventory)
                .Include(o => o.Material)
                .Include(o => o.Product)
                .Include(o => o.Certificate)
                .Include(o => o.Lines).ThenInclude(l => l.Uom)
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static QuarantineOrderResponseDto ToDto(QuarantineOrder o)
        {
            var (sourceZoneAr, sourceZoneEn) = o.SourceZone.GetBilingualNames();
            var (kindAr, kindEn) = o.Kind.GetBilingualNames();
            var (statusAr, statusEn) = o.Status.GetBilingualNames();
            return new QuarantineOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                InventoryId = o.InventoryId,
                InventoryCode = o.Inventory.Code,
                InventoryNameEn = o.Inventory.NameEn,
                InventoryNameAr = o.Inventory.NameAr,
                SourceZone = o.SourceZone,
                SourceZoneNameEn = sourceZoneEn,
                SourceZoneNameAr = sourceZoneAr,
                Kind = o.Kind,
                KindNameEn = kindEn,
                KindNameAr = kindAr,
                MaterialId = o.MaterialId,
                MaterialNumber = o.Material?.MaterialNumber,
                MaterialNameEn = o.Material?.NameEn,
                MaterialNameAr = o.Material?.NameAr,
                ProductId = o.ProductId,
                ProductNumber = o.Product?.ProductNumber,
                ProductNameEn = o.Product?.NameEn,
                ProductNameAr = o.Product?.NameAr,
                CertificateId = o.CertificateId,
                CertificateNumber = o.Certificate?.Number,
                Status = o.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,
                Notes = o.Notes,
                IsActive = o.IsActive,
                Lines = o.Lines.Select(l => new QuarantineOrderLineResponseDto
                {
                    Id = l.Id,
                    UomId = l.UomId,
                    UomBarcode = l.Uom?.Barcode ?? string.Empty,
                    BoxQuantity = l.Uom?.Quantity ?? 0m,
                    LineQuantity = l.Quantity
                }).ToList()
            };
        }
    }
}