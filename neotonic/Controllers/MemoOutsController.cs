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
    [Route("api/memoouts")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class MemoOutsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly ITransferOrderService _transfer;
        private readonly INotificationService _notifications;

        public MemoOutsController(AppDbContext context, IAuditLogService audit, ITransferOrderService transfer, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _transfer = transfer;
            _notifications = notifications;
        }

        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";

        // ============================================================
        // CREATE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateMemoOutOrderDto dto)
        {
            var inv = await _context.Inventories
                .FirstOrDefaultAsync(i => i.Id == dto.InventoryId && i.IsActive);
            if (inv is null)
                return BadRequest(new { message = "Inventory does not exist or is inactive|المخزون غير موجود أو غير نشط" });

            var acceptedLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == inv.Id && l.Zone == InventoryZones.Accepted && l.IsActive);
            if (acceptedLoc is null)
                return BadRequest(new { message = "Inventory has no accepted zone|المخزون لا يحتوي على منطقة مقبول" });

            var soldLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.Id == LocationIds.Sold && l.IsActive);
            if (soldLoc is null)
                return BadRequest(new { message = "Sold location is not seeded|موقع المباع غير مُهيأ" });

            var uomIds = dto.Lines.Select(l => l.UomId).ToList();
            if (uomIds.Distinct().Count() != uomIds.Count)
                return BadRequest(new { message = "Duplicate UOM in lines|وحدة قياس مكررة في السطور" });

            var boxes = await _context.UOMs.Where(u => uomIds.Contains(u.Id)).ToListAsync();
            if (boxes.Count != uomIds.Count)
                return BadRequest(new { message = "One or more UOMs do not exist|وحدة قياس واحدة أو أكثر غير موجودة" });

            foreach (var line in dto.Lines)
            {
                var box = boxes.First(b => b.Id == line.UomId);
                if (box.LocationId != acceptedLoc.Id)
                    return BadRequest(new { message = $"Box {box.Barcode} is not in {inv.NameEn}'s accepted zone|الصندوق {box.Barcode} ليس في منطقة المقبول الخاصة بـ {inv.NameEn}" });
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

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var totalQty = dto.Lines.Sum(l => l.Quantity);

                var transfer = await _transfer.CreateAsync(
                    acceptedLoc.Id,
                    soldLoc.Id,
                    kind, materialId, productId,
                    totalQty,
                    allowOffFlowDestination: true);

                await _transfer.SetLinesAsync(transfer.Id,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));

                var order = new MemoOut
                {
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    InventoryId = inv.Id,
                    Kind = kind,
                    MaterialId = materialId,
                    ProductId = productId,
                    Quantity = totalQty,
                    Status = MemoOutStatuses.New,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    TransferOrderId = transfer.Id
                };
                if (dto.Number.HasValue) order.Number = dto.Number.Value;

                _context.MemoOuts.Add(order);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateMemoOutOrder",
                    $"Created memo out '{order.Number}' (Id: {order.Id}, Inventory: {inv.Code}, {dto.Lines.Count} line(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A memo out with this number already exists|مذكرة إخراج بهذا الرقم موجودة بالفعل" });
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // MARK DONE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.MemoOuts
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });
            if (order.Status != MemoOutStatuses.New)
                return Conflict(new { message = "Only New memo outs can be marked as Done|يمكن تعليم مذكرات الإخراج الجديدة كمكتملة فقط" });
            if (order.TransferOrderId is null)
                return Conflict(new { message = "Memo out has no transfer order|مذكرة الإخراج لا تحتوي على أمر تحويل" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _transfer.MarkDoneAsync(order.TransferOrderId.Value);
                order.Status = MemoOutStatuses.Done;
                await _notifications.NotifyRolesAsync(
                    new[] { "Warehouse", "Warehouse Keeper" },
                    $"Memo out {order.Number} is Done; execute it to issue the boxes|مذكرة الإخراج {order.Number} مكتملة؛ قم بتنفيذها لصرف الصناديق",
                    NotificationRelatedTypes.MemoOutDone,
                    relatedId: order.Id,
                    type: NotificationKinds.Action);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "MarkMemoOutDone",
                    $"Marked memo out '{order.Number}' Done (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // EXECUTE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, Warehouse, Warehouse Keeper")]
        [HttpPut("{id}/execute")]
        public async Task<IActionResult> Execute(int id, ExecuteMemoOutOrderDto dto)
        {
            var order = await _context.MemoOuts
                .Include(o => o.TransferOrder).ThenInclude(t => t!.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });
            if (order.Status != MemoOutStatuses.Done)
                return Conflict(new { message = "Only Done memo outs can be executed|يمكن تنفيذ مذكرات الإخراج المكتملة فقط" });
            if (order.TransferOrderId is null || order.TransferOrder is null)
                return Conflict(new { message = "Memo out has no transfer order|مذكرة الإخراج لا تحتوي على أمر تحويل" });

            var scanned = dto.ScannedUomIds.Distinct().ToList();
            var lineUoms = order.TransferOrder.Lines.Select(l => l.UomId).ToList();
            var missing = lineUoms.Except(scanned).ToList();
            var extra = scanned.Except(lineUoms).ToList();
            if (missing.Count > 0 || extra.Count > 0)
                return BadRequest(new
                {
                    message = "Scanned UOMs do not match the memo out's UOMs exactly|وحدات القياس الممسوحة لا تطابق وحدات قياس مذكرة الإخراج تماماً",
                    missing = missing,
                    extra = extra
                });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _transfer.FinishAsync(order.TransferOrderId.Value, scanned);
                order.Status = MemoOutStatuses.Executed;
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MemoOutDone, order.Id);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "ExecuteMemoOutOrder",
                    $"Executed memo out '{order.Number}' (Id: {order.Id}, scanned {scanned.Count})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // UPDATE (New only)
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateMemoOutOrderDto dto)
        {
            var order = await _context.MemoOuts
                .Include(o => o.TransferOrder).ThenInclude(t => t!.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });
            if (order.Status != MemoOutStatuses.New)
                return Conflict(new { message = "Only New memo outs can be edited|يمكن تعديل مذكرات الإخراج الجديدة فقط" });
            if (order.TransferOrder is null || order.TransferOrderId is null)
                return Conflict(new { message = "Memo out has no transfer order|مذكرة الإخراج لا تحتوي على أمر تحويل" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.Lines is not null)
            {
                var uomIds = dto.Lines.Select(l => l.UomId).ToList();
                if (uomIds.Distinct().Count() != uomIds.Count)
                    return BadRequest(new { message = "Duplicate UOM in lines|وحدة قياس مكررة في السطور" });

                var boxes = await _context.UOMs.Where(u => uomIds.Contains(u.Id)).ToListAsync();
                if (boxes.Count != uomIds.Count)
                    return BadRequest(new { message = "One or more UOMs do not exist|وحدة قياس واحدة أو أكثر غير موجودة" });

                var fromLocationId = order.TransferOrder.FromLocationId;

                foreach (var line in dto.Lines)
                {
                    var box = boxes.First(b => b.Id == line.UomId);
                    if (box.LocationId != fromLocationId)
                        return BadRequest(new { message = $"Box {box.Barcode} is not in the source zone|الصندوق {box.Barcode} ليس في منطقة المصدر" });
                    if (box.Quantity <= 0)
                        return BadRequest(new { message = $"Box {box.Barcode} has zero quantity|الصندوق {box.Barcode} كميته صفر" });
                    if (line.Quantity > box.Quantity)
                        return BadRequest(new { message = $"Line quantity exceeds box quantity for {box.Barcode}|كمية السطر تتجاوز كمية الصندوق {box.Barcode}" });
                }

                var kinds = boxes.Select(b => b.Kind).Distinct().ToList();
                if (kinds.Count > 1)
                    return BadRequest(new { message = "All boxes must be the same kind|يجب أن تكون جميع الصناديق من نفس النوع" });
                if (kinds[0] != order.Kind)
                    return BadRequest(new { message = "New lines must be of the same kind as the memo out|يجب أن تكون السطور الجديدة من نفس نوع مذكرة الإخراج" });
                if (order.Kind == UOMKinds.Material)
                {
                    var mids = boxes.Select(b => b.MaterialId).Distinct().ToList();
                    if (mids.Count != 1 || mids[0] != order.MaterialId)
                        return BadRequest(new { message = "New lines must be of the same material|يجب أن تكون السطور الجديدة من نفس المادة" });
                }
                else
                {
                    var pids = boxes.Select(b => b.ProductId).Distinct().ToList();
                    if (pids.Count != 1 || pids[0] != order.ProductId)
                        return BadRequest(new { message = "New lines must be of the same product|يجب أن تكون السطور الجديدة من نفس المنتج" });
                }

                await _transfer.SetLinesAsync(order.TransferOrderId.Value,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));

                var totalQty = dto.Lines.Sum(l => l.Quantity);
                order.Quantity = totalQty;
                order.TransferOrder.Quantity = totalQty;
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateMemoOutOrder",
                $"Updated memo out (Id: {order.Id}, Number: {order.Number})",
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
            [FromQuery] MemoOutStatuses? status = null,
            [FromQuery] int? inventoryId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.MemoOuts
                .Include(o => o.Inventory)
                .Include(o => o.Material)
                .Include(o => o.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .AsQueryable();

            if (status.HasValue) query = query.Where(o => o.Status == status.Value);
            if (inventoryId.HasValue) query = query.Where(o => o.InventoryId == inventoryId.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var total = await ordered.CountAsync();
            var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<MemoOutOrderResponseDto>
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
            var exists = await _context.MemoOuts.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var order = await _context.MemoOuts.FindAsync(id);
            if (order is null) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateMemoOut" : "DeactivateMemoOut",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} memo out '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Memo out {(dto.IsActive ? "activated" : "deactivated")} successfully|مذكرة الإخراج {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.MemoOuts
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Memo out not found|مذكرة الإخراج غير موجود" });
            if (order.Status != MemoOutStatuses.New)
                return Conflict(new { message = "Only New memo outs can be deleted|يمكن حذف مذكرات الإخراج الجديدة فقط" });
            if (order.TransferOrder is not null
                && order.TransferOrder.Status is not (TransferOrderStatuses.New or TransferOrderStatuses.Cancelled))
                return Conflict(new { message = "Cannot delete: transfer order is already Done or Executed|لا يمكن الحذف: أمر التحويل تم بالفعل أو نُفّذ" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.MemoOuts.Remove(order);
                if (order.TransferOrder is not null)
                    _context.TransferOrders.Remove(order.TransferOrder);

                await _context.SaveChangesAsync();
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MemoOutDone, id);
                await tx.CommitAsync();

                await _audit.LogAsync(User, "DeleteMemoOutOrder",
                    $"Deleted memo out '{order.Number}' (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { message = "Memo out deleted successfully|تم حذف مذكرة الإخراج بنجاح" });
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync();
                return Conflict(await _context.GetDeleteConflictsAsync(order));
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private async Task<MemoOutOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.MemoOuts
                .Include(o => o.Inventory)
                .Include(o => o.Material)
                .Include(o => o.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static MemoOutOrderResponseDto ToDto(MemoOut o)
        {
            var (kindAr, kindEn) = o.Kind.GetBilingualNames();
            var (statusAr, statusEn) = o.Status.GetBilingualNames();
            return new MemoOutOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                InventoryId = o.InventoryId,
                InventoryCode = o.Inventory.Code,
                InventoryNameEn = o.Inventory.NameEn,
                InventoryNameAr = o.Inventory.NameAr,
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
                Quantity = o.Quantity,
                Status = o.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,
                Notes = o.Notes,
                IsActive = o.IsActive,
                TransferOrder = o.TransferOrder is null ? null : new TransferOrderResponseDto
                {
                    Id = o.TransferOrder.Id,
                    Kind = o.TransferOrder.Kind,
                    KindNameEn = o.TransferOrder.Kind.GetBilingualNames().En,
                    KindNameAr = o.TransferOrder.Kind.GetBilingualNames().Ar,
                    FromLocationId = o.TransferOrder.FromLocationId,
                    FromLocationCode = o.TransferOrder.FromLocation?.Code ?? string.Empty,
                    ToLocationId = o.TransferOrder.ToLocationId,
                    ToLocationCode = o.TransferOrder.ToLocation?.Code ?? string.Empty,
                    MaterialId = o.TransferOrder.MaterialId,
                    MaterialNumber = o.TransferOrder.Material?.MaterialNumber ?? string.Empty,
                    MaterialNameEn = o.TransferOrder.Material?.NameEn ?? string.Empty,
                    MaterialNameAr = o.TransferOrder.Material?.NameAr ?? string.Empty,
                    ProductId = o.TransferOrder.ProductId,
                    ProductNumber = o.TransferOrder.Product?.ProductNumber ?? string.Empty,
                    ProductNameEn = o.TransferOrder.Product?.NameEn ?? string.Empty,
                    ProductNameAr = o.TransferOrder.Product?.NameAr ?? string.Empty,
                    Quantity = o.TransferOrder.Quantity,
                    SatisfiedQuantity = o.TransferOrder.Lines.Sum(l => l.Quantity),
                    Status = o.TransferOrder.Status,
                    StatusNameEn = o.TransferOrder.Status.GetBilingualNames().En,
                    StatusNameAr = o.TransferOrder.Status.GetBilingualNames().Ar,
                    ExecutedAt = o.TransferOrder.ExecutedAt,
                    Lines = o.TransferOrder.Lines.Select(l => new TransferOrderLineResponseDto
                    {
                        Id = l.Id,
                        UomId = l.UomId,
                        UomBarcode = l.Uom?.Barcode ?? string.Empty,
                        UomLocationId = l.Uom?.LocationId,
                        UomLocationCode = l.Uom?.Location?.Code,
                        UomLocationNameEn = l.Uom?.Location?.NameEn,
                        UomLocationNameAr = l.Uom?.Location?.NameAr,
                        BoxQuantity = l.Uom?.Quantity ?? 0m,
                        LineQuantity = l.Quantity,
                        IsScanned = l.IsScanned,
                        ShelfId = l.Uom?.ShelfId
                    }).ToList()
                }
            };
        }
    }
}