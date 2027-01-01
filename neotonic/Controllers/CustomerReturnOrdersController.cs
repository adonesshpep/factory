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
    [Route("api/customerreturnorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class CustomerReturnOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITransferOrderService _transfer;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public CustomerReturnOrdersController(AppDbContext context, ITransferOrderService transfer, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _transfer = transfer;
            _audit = audit;
            _notifications = notifications;
        }

        // ============================================================
        // CREATE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, QA, Quality Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateCustomerReturnOrderDto dto)
        {
            var memoOut = await _context.MemoOuts
                .Include(o => o.TransferOrder).ThenInclude(t => t!.Lines)
                .FirstOrDefaultAsync(o => o.Id == dto.MemoOutId);
            if (memoOut is null || !memoOut.IsActive)
                return BadRequest(new { message = "Memo out does not exist or is inactive" });
            if (memoOut.Status != MemoOutStatuses.Executed)
                return BadRequest(new { message = "Only executed memo outs can be returned" });
            if (memoOut.TransferOrderId is null || memoOut.TransferOrder is null)
                return BadRequest(new { message = "Memo out has no transfer order" });

            var soldLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.Id == LocationIds.Sold && l.IsActive);
            if (soldLoc is null)
                return BadRequest(new { message = "Sold location is not seeded" });

            var destLoc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == memoOut.InventoryId && l.Zone == InventoryZones.Quarantine && l.IsActive);
            if (destLoc is null)
                return BadRequest(new { message = "Inventory has no quarantine zone" });

            // Duplicate UOM check
            var uomIds = dto.Lines.Select(l => l.UomId).ToList();
            if (uomIds.Distinct().Count() != uomIds.Count)
                return BadRequest(new { message = "Duplicate UOM in lines" });

            var memoOutUomIds = memoOut.TransferOrder.Lines.Select(l => l.UomId).ToHashSet();

            var boxes = await _context.UOMs.Where(u => uomIds.Contains(u.Id)).ToListAsync();
            if (boxes.Count != uomIds.Count)
                return BadRequest(new { message = "One or more UOMs do not exist" });

            foreach (var line in dto.Lines)
            {
                var box = boxes.First(b => b.Id == line.UomId);
                if (!memoOutUomIds.Contains(box.Id))
                    return BadRequest(new { message = $"Box {box.Barcode} was not part of memo out '{memoOut.Number}'" });
                if (box.LocationId != soldLoc.Id)
                    return BadRequest(new { message = $"Box {box.Barcode} is not at Sold" });
                if (box.Quantity <= 0)
                    return BadRequest(new { message = $"Box {box.Barcode} has zero quantity" });
                if (line.Quantity > box.Quantity)
                    return BadRequest(new { message = $"Line quantity exceeds box quantity for {box.Barcode}" });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var totalQty = dto.Lines.Sum(l => l.Quantity);

                var transfer = await _transfer.CreateAsync(
                    soldLoc.Id,
                    destLoc.Id,
                    memoOut.Kind,
                    memoOut.MaterialId,
                    memoOut.ProductId,
                    totalQty,
                    allowOffFlowDestination: true);

                await _transfer.SetLinesAsync(transfer.Id,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));

                var order = new CustomerReturnOrder
                {
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    MemoOutId = memoOut.Id,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    TransferOrderId = transfer.Id
                };
                if (dto.Number.HasValue) order.Number = dto.Number.Value;

                _context.CustomerReturnOrders.Add(order);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateCustomerReturnOrder",
                    $"Created customer return order '{order.Number}' (Id: {order.Id}, MemoOut: {memoOut.Number}, {dto.Lines.Count} line(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A customer return order with this number already exists" });
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // UPDATE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, QA, Quality Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateCustomerReturnOrderDto dto)
        {
            var order = await _context.CustomerReturnOrders
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });
            if (order.TransferOrder is null || order.TransferOrderId is null)
                return Conflict(new { message = "Order has no transfer order" });
            if (order.TransferOrder.Status != TransferOrderStatuses.New)
                return Conflict(new { message = "Only New customer return orders can be edited" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.Lines is not null)
            {
                var memoOut = await _context.MemoOuts
                    .Include(o => o.TransferOrder).ThenInclude(t => t!.Lines)
                    .FirstAsync(o => o.Id == order.MemoOutId);

                var uomIds = dto.Lines.Select(l => l.UomId).ToList();
                if (uomIds.Distinct().Count() != uomIds.Count)
                    return BadRequest(new { message = "Duplicate UOM in lines" });

                var memoOutUomIds = memoOut.TransferOrder!.Lines.Select(l => l.UomId).ToHashSet();
                var boxes = await _context.UOMs.Where(u => uomIds.Contains(u.Id)).ToListAsync();
                if (boxes.Count != uomIds.Count)
                    return BadRequest(new { message = "One or more UOMs do not exist" });

                foreach (var line in dto.Lines)
                {
                    var box = boxes.First(b => b.Id == line.UomId);
                    if (!memoOutUomIds.Contains(box.Id))
                        return BadRequest(new { message = $"Box {box.Barcode} was not part of the memo out" });
                    if (box.LocationId != LocationIds.Sold)
                        return BadRequest(new { message = $"Box {box.Barcode} is not at Sold" });
                    if (box.Quantity <= 0)
                        return BadRequest(new { message = $"Box {box.Barcode} has zero quantity" });
                    if (line.Quantity > box.Quantity)
                        return BadRequest(new { message = $"Line quantity exceeds box quantity for {box.Barcode}" });
                }

                await _transfer.SetLinesAsync(order.TransferOrderId.Value,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));

                var totalQty = dto.Lines.Sum(l => l.Quantity);
                order.TransferOrder.Quantity = totalQty;
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateCustomerReturnOrder",
                $"Updated customer return order (Id: {order.Id}, Number: {order.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // SET LINES (alias — same as Update with Lines only)
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, QA, Quality Manager")]
        [HttpPut("{id}/lines")]
        public async Task<IActionResult> SetLines(int id, DTOs.SetTransferLinesDto dto)
        {
            var order = await _context.CustomerReturnOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });
            if (order.TransferOrderId is null) return BadRequest(new { message = "Order has no transfer order" });

            try
            {
                await _transfer.SetLinesAsync(order.TransferOrderId.Value,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));
            }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _audit.LogAsync(User, "SetCustomerReturnOrderLines",
                $"Set {dto.Lines.Count} line(s) on customer return order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // MARK DONE
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, QA, Quality Manager")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.CustomerReturnOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });

            try { await _transfer.MarkDoneAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.NotifyRolesAsync(
                new[] { "Warehouse", "Warehouse Keeper" },
                $"Customer return order {order.Number} is Done; finish it to receive the returned boxes|أمر إرجاع العميل {order.Number} مكتمل؛ قم بإنهائه لاستلام الصناديق المرتجعة",
                NotificationRelatedTypes.CustomerReturnOrderDone,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "MarkCustomerReturnOrderDone",
                $"Marked customer return order '{order.Number}' Done (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // CANCEL
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Sales, QA, Quality Manager")]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.CustomerReturnOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });

            try { await _transfer.CancelAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.CustomerReturnOrderDone, order.Id);

            await _audit.LogAsync(User, "CancelCustomerReturnOrder",
                $"Cancelled customer return order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // FINISH (execute — scans + moves)
        // ============================================================
        [Authorize(Roles = "Admin, Manager, Warehouse, Warehouse Keeper, QA, Quality Manager")]
        [HttpPut("{id}/finish")]
        public async Task<IActionResult> Finish(int id, FinishTransferOrderDto dto)
        {
            var order = await _context.CustomerReturnOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });

            try { await _transfer.FinishAsync(order.TransferOrderId.Value, dto.ScannedUomIds); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.CustomerReturnOrderDone, order.Id);

            await _audit.LogAsync(User, "FinishCustomerReturnOrder",
                $"Finished customer return order '{order.Number}' (Id: {order.Id}, scanned {dto.ScannedUomIds.Count})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // RETURNABLE LINES for a MemoOut (helper for the create form)
        // ============================================================
        [HttpGet("returnable/{memoOutId}")]
        public async Task<IActionResult> ReturnableLines(int memoOutId)
        {
            var memoOut = await _context.MemoOuts
                .Include(o => o.TransferOrder).ThenInclude(t => t!.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u!.Location)
                .FirstOrDefaultAsync(o => o.Id == memoOutId);
            if (memoOut is null) return NotFound(new { message = "Memo out not found" });
            if (memoOut.Status != MemoOutStatuses.Executed)
                return Conflict(new { message = "Only executed memo outs can be returned" });
            if (memoOut.TransferOrder is null)
                return Conflict(new { message = "Memo out has no transfer order" });

            var soldLoc = await _context.Locations.FirstOrDefaultAsync(l => l.Id == LocationIds.Sold);
            if (soldLoc is null) return Ok(Array.Empty<ReturnableLineDto>());

            var lines = memoOut.TransferOrder.Lines
                .Where(l => l.Uom != null
                         && l.Uom.LocationId == soldLoc.Id
                         && l.Uom.Quantity > 0)
                .Select(l => new ReturnableLineDto
                {
                    UomId = l.UomId,
                    UomBarcode = l.Uom!.Barcode,
                    BoxQuantity = l.Uom.Quantity,
                    SoldLineQuantity = l.Quantity,
                    LocationId = l.Uom.LocationId,
                    LocationCode = l.Uom.Location?.Code ?? string.Empty
                })
                .ToList();

            return Ok(lines);
        }

        // ============================================================
        // READ
        // ============================================================
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? memoOutId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.CustomerReturnOrders
                .Include(o => o.MemoOut)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .AsQueryable();

            if (memoOutId.HasValue) query = query.Where(o => o.MemoOutId == memoOutId.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var total = await ordered.CountAsync();
            var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<CustomerReturnOrderResponseDto>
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
            var exists = await _context.CustomerReturnOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var order = await _context.CustomerReturnOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateCustomerReturnOrder" : "DeactivateCustomerReturnOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} customer return order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Customer return order {(dto.IsActive ? "activated" : "deactivated")} successfully" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.CustomerReturnOrders
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Customer return order not found|أمر إرجاع العميل غير موجود" });

            if (order.TransferOrder is not null
                && order.TransferOrder.Status is not (TransferOrderStatuses.New or TransferOrderStatuses.Cancelled))
                return Conflict(new { message = "Cannot delete: transfer order has already been Done or Executed|لا يمكن الحذف: أمر التحويل تم بالفعل أو نُفّذ" });

            _context.CustomerReturnOrders.Remove(order);
            if (order.TransferOrder is not null) _context.TransferOrders.Remove(order.TransferOrder);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException) { return Conflict(await _context.GetDeleteConflictsAsync(order)); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.CustomerReturnOrderDone, order.Id);

            await _audit.LogAsync(User, "DeleteCustomerReturnOrder",
                $"Deleted customer return order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Customer return order deleted successfully|تم حذف أمر إرجاع العميل بنجاح" });
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private async Task<CustomerReturnOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.CustomerReturnOrders
                .Include(o => o.MemoOut)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static CustomerReturnOrderResponseDto ToDto(CustomerReturnOrder o)
        {
            return new CustomerReturnOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                MemoOutId = o.MemoOutId,
                MemoOutNumber = o.MemoOut.Number,
                Notes = o.Notes,
                IsActive = o.IsActive,
                TransferOrder = o.TransferOrder is null ? null : ToTransferDto(o.TransferOrder)
            };
        }

        private static TransferOrderResponseDto ToTransferDto(TransferOrder t)
        {
            var (statusAr, statusEn) = t.Status.GetBilingualNames();
            var (kindAr, kindEn) = t.Kind.GetBilingualNames();
            return new TransferOrderResponseDto
            {
                Id = t.Id,
                Kind = t.Kind,
                KindNameEn = kindEn,
                KindNameAr = kindAr,
                FromLocationId = t.FromLocationId,
                FromLocationCode = t.FromLocation?.Code ?? string.Empty,
                ToLocationId = t.ToLocationId,
                ToLocationCode = t.ToLocation?.Code ?? string.Empty,
                MaterialId = t.MaterialId,
                MaterialNumber = t.Material?.MaterialNumber ?? string.Empty,
                MaterialNameEn = t.Material?.NameEn ?? string.Empty,
                MaterialNameAr = t.Material?.NameAr ?? string.Empty,
                ProductId = t.ProductId,
                ProductNumber = t.Product?.ProductNumber ?? string.Empty,
                ProductNameEn = t.Product?.NameEn ?? string.Empty,
                ProductNameAr = t.Product?.NameAr ?? string.Empty,
                Quantity = t.Quantity,
                SatisfiedQuantity = t.Lines.Sum(l => l.Quantity),
                Status = t.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,
                ExecutedAt = t.ExecutedAt,
                Lines = t.Lines.Select(l => new TransferOrderLineResponseDto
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
            };
        }
    }
}