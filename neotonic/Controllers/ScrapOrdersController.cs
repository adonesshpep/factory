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
    [Route("api/scraporders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class ScrapOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITransferOrderService _transfer;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public ScrapOrdersController(AppDbContext context, ITransferOrderService transfer, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _transfer = transfer;
            _audit = audit;
            _notifications = notifications;
        }

        [Authorize(Roles = "Admin, Manager, Technical, Lab, Warehouse, Warehouse Keeper, Sales, Production, Quality Manager, QA, Maintenance, Accounting, Financial Manager, Marketing Manager, Marketing Representative, HR, User, MultiRoles")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateScrapOrderDto dto)
        {
            var material = await _context.Materials
                .FirstOrDefaultAsync(m => m.Id == dto.MaterialId);
            if (material is null || !material.IsActive)
                return BadRequest(new { message = "Material does not exist or is inactive|المادة غير موجود أو غير نشط" });

            var from = await _context.Locations
                .FirstOrDefaultAsync(l => l.Id == dto.FromLocationId);
            if (from is null || !from.IsActive)
                return BadRequest(new { message = "Source location does not exist or is inactive|Source location غير موجود أو غير نشط" });
            if (from.Id == LocationIds.Scrap)
                return BadRequest(new { message = "Source cannot be the scrap location|لا يمكن أن يكون المصدر موقع الإتلاف" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var transfer = await _transfer.CreateAsync(
                    from.Id, LocationIds.Scrap, material.Id, dto.Quantity,
                    allowOffFlowDestination: true);

                var order = new ScrapOrder
                {
                    Number = dto.Number.Trim(),
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    TransferOrderId = transfer.Id
                };
                _context.ScrapOrders.Add(order);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateScrapOrder",
                    $"Created scrap order '{order.Number}' (Id: {order.Id}, TransferOrder: {transfer.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A scrap order with this number already exists|أمر إتلاف بهذا الرقم موجود بالفعل" });
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Admin, Manager")]
                [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateScrapOrderDto dto)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            if (!string.IsNullOrWhiteSpace(dto.Number)) order.Number = dto.Number.Trim();
            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A scrap order with this number already exists|أمر إتلاف بهذا الرقم موجود بالفعل" });
            }

            await _audit.LogAsync(User, "UpdateScrapOrder",
                $"Updated scrap order (Id: {order.Id}, Number: {order.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, Technical, Lab, Warehouse, Warehouse Keeper, Sales, Production, Quality Manager, QA, Maintenance, Accounting, Financial Manager, Marketing Manager, Marketing Representative, HR, User, MultiRoles")]
        [HttpPut("{id}/lines")]
        public async Task<IActionResult> SetLines(int id, SetTransferLinesDto dto)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });
            if (order.TransferOrderId is null) return BadRequest(new { message = "Order has no transfer order|الأمر لا يحتوي على أمر تحويل" });

            try
            {
                await _transfer.SetLinesAsync(order.TransferOrderId.Value,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));
            }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.CloseRejectedCertificateTasksForBoxesAsync(dto.Lines.Select(l => l.UomId));

            await _audit.LogAsync(User, "SetScrapOrderLines",
                $"Set {dto.Lines.Count} line(s) on scrap order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, QA, Quality Manager")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            try { await _transfer.MarkDoneAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.NotifyRolesAsync(
                new[] { "Warehouse", "Warehouse Keeper" },
                $"Scrap order {order.Number} is Done; finish it to move the boxes to Scrap|أمر الإتلاف {order.Number} مكتمل؛ قم بإنهائه لنقل الصناديق إلى الإتلاف",
                NotificationRelatedTypes.ScrapOrderDone,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "MarkScrapOrderDone",
                $"Marked scrap order '{order.Number}' Done (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, QA, Quality Manager")]
                [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            try { await _transfer.CancelAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.ScrapOrderDone, order.Id);

            await _audit.LogAsync(User, "CancelScrapOrder",
                $"Cancelled scrap order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, Warehouse, Warehouse Keeper")]
                [HttpPut("{id}/finish")]
        public async Task<IActionResult> Finish(int id, FinishTransferOrderDto dto)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            try { await _transfer.FinishAsync(order.TransferOrderId.Value, dto.ScannedUomIds); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.ScrapOrderDone, order.Id);

            await _audit.LogAsync(User, "FinishScrapOrder",
                $"Finished scrap order '{order.Number}' (Id: {order.Id}, scanned {dto.ScannedUomIds.Count})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [HttpGet("{id}/candidates")]
        public async Task<IActionResult> Candidates(int id)
        {
            var order = await _context.ScrapOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });
            return Ok(await _transfer.GetCandidatesAsync(order.TransferOrderId.Value));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.ScrapOrders
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)   // ← add this line
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom)
                .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);

            var totalCount = await query.CountAsync();
            var orders = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<ScrapOrderResponseDto>
            {
                Items = orders.Select(ToDto).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.ScrapOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.ScrapOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateScrapOrder" : "DeactivateScrapOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} scrap order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Scrap order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر الإتلاف {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.ScrapOrders
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Scrap order not found|أمر الإتلاف غير موجود" });

            if (order.TransferOrder is not null
                && order.TransferOrder.Status is not (TransferOrderStatuses.New or TransferOrderStatuses.Cancelled))
                return Conflict(new { message = "Cannot delete: transfer order has already been Done or Executed|لا يمكن الحذف: أمر التحويل تم بالفعل أو نُفّذ" });

            _context.ScrapOrders.Remove(order);
            if (order.TransferOrder is not null) _context.TransferOrders.Remove(order.TransferOrder);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(order);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.ScrapOrderDone, order.Id);

            await _audit.LogAsync(User, "DeleteScrapOrder",
                $"Deleted scrap order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Scrap order deleted successfully|تم حذف أمر الإتلاف بنجاح" });
        }

        private async Task<ScrapOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.ScrapOrders
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Product)   // ← add this line
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom).ThenInclude(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static ScrapOrderResponseDto ToDto(ScrapOrder o) => new()
        {
            Id = o.Id,
            Number = o.Number,
            OrderDate = o.OrderDate,
            Notes = o.Notes,
            IsActive = o.IsActive,
            TransferOrder = o.TransferOrder is null ? null : TransferDtoMapper.ToDto(o.TransferOrder)
        };
    }
}