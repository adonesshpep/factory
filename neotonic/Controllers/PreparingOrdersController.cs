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
    [Route("api/preparingorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class PreparingOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITransferOrderService _transfer;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public PreparingOrdersController(AppDbContext context, ITransferOrderService transfer, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _transfer = transfer;
            _audit = audit;
            _notifications = notifications;
        }

        [Authorize(Roles = "Admin, Manager, Production")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreatePreparingOrderDto dto)
        {
            var protocol = await _context.Protocols
                .Include(p => p.StepType)
                .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId);
            if (protocol is null || !protocol.IsActive)
                return BadRequest(new { message = "Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط" });
            if (!PreparingStepType.Matches(protocol.StepType))
                return BadRequest(new { message = "Protocol is not a preparing protocol|البروتوكول ليس بروتوكول تجهيز" });

            var material = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.MaterialId);
            if (material is null || !material.IsActive)
                return BadRequest(new { message = "Material does not exist or is inactive|المادة غير موجود أو غير نشط" });
            if (material.MaterialType.FlowId is null)
                return BadRequest(new { message = "Material type has no flow configured|نوع المادة ليس لديه مسار مُعد" });

            var preparingInvId = InventoryIds.Preparing;

            var steps = await _context.FlowSteps
                .Where(s => s.FlowId == material.MaterialType.FlowId.Value)
                .OrderBy(s => s.OrderIndex)
                .Include(s => s.Location)
                .ToListAsync();

            var toStep = steps.FirstOrDefault(s => s.Location.InventoryId == preparingInvId);
            if (toStep is null)
                return BadRequest(new { message = "This material's flow does not include Preparing; it cannot have a preparing order|مسار هذه المادة لا يتضمن التجهيز؛ لا يمكن أن يكون لها أمر تجهيز" });

            var previousStep = steps.LastOrDefault(s => s.OrderIndex < toStep.OrderIndex);
            if (previousStep?.Location.InventoryId is null)
                return BadRequest(new { message = "This material's flow starts in Preparing; it cannot have a preparing order|مسار هذه المادة يبدأ في التجهيز؛ لا يمكن أن يكون لها أمر تجهيز" });

            var fromLocation = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == previousStep.Location.InventoryId && l.Zone == InventoryZones.Accepted);
            if (fromLocation is null)
                return BadRequest(new { message = "Source inventory has no Accepted zone|مخزون المصدر لا يحتوي على منطقة مقبول" });

            // First virtual step from the protocol.
            var protocolLocations = await _context.GetProtocolLocationsAsync(protocol.Id);
            if (protocolLocations.Count == 0)
                return BadRequest(new { message = "Protocol has no steps with virtual locations configured|البروتوكول لا يحتوي على خطوات بمواقع افتراضية مُعدة" });

            var firstVLocation = protocolLocations[0];

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var transfer = await _transfer.CreateAsync(
                    fromLocation.Id, firstVLocation.Id, material.Id, dto.Quantity,
                    allowOffFlowDestination: true);

                var order = new PreparingOrder
                {
                    Number = dto.Number.Trim(),
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    ProtocolId = protocol.Id,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    TransferOrderId = transfer.Id
                };
                _context.PreparingOrders.Add(order);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreatePreparingOrder",
                    $"Created preparing order '{order.Number}' (Id: {order.Id}, TransferOrder: {transfer.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A preparing order with this number already exists|أمر تجهيز بهذا الرقم موجود بالفعل" });
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Admin, Manager, Production")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdatePreparingOrderDto dto)
        {
            var order = await _context.PreparingOrders
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            if (!string.IsNullOrWhiteSpace(dto.Number)) order.Number = dto.Number.Trim();
            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.ProtocolId.HasValue)
            {
                var protocol = await _context.Protocols
                    .Include(p => p.StepType)
                    .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId.Value);
                if (protocol is null || !protocol.IsActive)
                    return BadRequest(new { message = "Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط" });
                if (!PreparingStepType.Matches(protocol.StepType))
                    return BadRequest(new { message = "Protocol is not a preparing protocol|البروتوكول ليس بروتوكول تجهيز" });
                order.ProtocolId = protocol.Id;
            }

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A preparing order with this number already exists|أمر تجهيز بهذا الرقم موجود بالفعل" });
            }

            await _audit.LogAsync(User, "UpdatePreparingOrder",
                $"Updated preparing order (Id: {order.Id}, Number: {order.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, Production")]
        [HttpPut("{id}/lines")]
        public async Task<IActionResult> SetLines(int id, SetTransferLinesDto dto)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });
            if (order.TransferOrderId is null) return BadRequest(new { message = "Order has no transfer order|الأمر لا يحتوي على أمر تحويل" });

            try
            {
                await _transfer.SetLinesAsync(order.TransferOrderId.Value,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));
            }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _audit.LogAsync(User, "SetPreparingOrderLines",
                $"Set {dto.Lines.Count} line(s) on preparing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, Production")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            try { await _transfer.MarkDoneAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.NotifyRolesAsync(
                new[] { "Warehouse", "Warehouse Keeper" },
                $"Preparing order {order.Number} is Done; finish it to move the boxes|أمر التجهيز {order.Number} مكتمل؛ قم بإنهائه لنقل الصناديق",
                NotificationRelatedTypes.PreparingOrderDone,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "MarkPreparingOrderDone",
                $"Marked preparing order '{order.Number}' Done (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Manager, Production")]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            try { await _transfer.CancelAsync(order.TransferOrderId.Value); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PreparingOrderDone, order.Id);

            await _audit.LogAsync(User, "CancelPreparingOrder",
                $"Cancelled preparing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [Authorize(Roles = "Admin, Production, Warehouse, Warehouse Keeper")]
        [HttpPut("{id}/finish")]
        public async Task<IActionResult> Finish(int id, FinishTransferOrderDto dto)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null)
                return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            var transfer = await _context.TransferOrders
                .Include(t => t.Lines).ThenInclude(l => l.Uom)
                .FirstOrDefaultAsync(t => t.Id == order.TransferOrderId.Value);
            if (transfer is null) return NotFound(new { message = "Transfer order not found|أمر التحويل غير موجود" });
            if (transfer.Status != TransferOrderStatuses.Done)
                return BadRequest(new { message = "Only a Done transfer order can be finished|يمكن إنهاء أمر التحويل المكتمل فقط" });

            var scanned = dto.ScannedUomIds.Distinct().ToList();
            if (scanned.Count == 0)
                return BadRequest(new { message = "No boxes were scanned|لم يتم مسح أي صناديق" });

            // Strict match — the scanned UOMs must equal the lines set at creation.
            var lineUoms = transfer.Lines.Select(l => l.UomId).ToList();
            var missing = lineUoms.Except(scanned).ToList();
            var extra = scanned.Except(lineUoms).ToList();
            if (missing.Count > 0 || extra.Count > 0)
                return BadRequest(new
                {
                    message = "Scanned UOMs do not match the preparing order's UOMs exactly|وحدات القياس الممسوحة لا تطابق وحدات قياس أمر التجهيز تماماً",
                    missing = missing,
                    extra = extra
                });

            try
            {
                await _transfer.FinishAsync(transfer.Id, scanned);
            }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PreparingOrderDone, order.Id);

            var destLoc = await _context.Locations
                .Where(l => l.Id == transfer.ToLocationId)
                .Select(l => new { l.NameEn, l.NameAr })
                .FirstOrDefaultAsync();
            await _notifications.NotifyRolesAsync(
                new[] { "Production" },
                destLoc is not null
                    ? $"Preparing order {order.Number} is at {destLoc.NameEn} — ready to process|أمر التجهيز {order.Number} موجود في {destLoc.NameAr} — جاهز للمعالجة"
                    : $"Preparing order {order.Number} transfer finished — ready to process|أمر التجهيز {order.Number} تم تحويله — جاهز للمعالجة",
                NotificationRelatedTypes.PreparingStepReady,
                relatedId: order.Id,
                type: NotificationKinds.Info);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "FinishPreparingOrder",
                $"Finished preparing order '{order.Number}' (Id: {order.Id}, moved {scanned.Count} box(es))",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        //the old losen finish we might go back to it no one knows the mind of those people
        //[Authorize(Roles = "Admin, Production, Warehouse Keeper")]
        //[HttpPut("{id}/finish")]
        //public async Task<IActionResult> Finish(int id, FinishTransferOrderDto dto)
        //{
        //    var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
        //    if (order is null || order.TransferOrderId is null)
        //        return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

        //    var transfer = await _context.TransferOrders
        //        .Include(t => t.Lines).ThenInclude(l => l.Uom)
        //        .FirstOrDefaultAsync(t => t.Id == order.TransferOrderId.Value);
        //    if (transfer is null) return NotFound(new { message = "Transfer order not found|أمر التحويل غير موجود" });
        //    if (transfer.Status != TransferOrderStatuses.Done)
        //        return BadRequest(new { message = "Only a Done transfer order can be finished|يمكن إنهاء أمر التحويل المكتمل فقط" });

        //    var scanned = dto.ScannedUomIds.Distinct().ToList();
        //    if (scanned.Count == 0)
        //        return BadRequest(new { message = "No boxes were scanned|لم يتم مسح أي صناديق" });

        //    var existingOrigins = new List<(int LineId, UomOrigin Origin)>();
        //    foreach (var line in transfer.Lines)
        //    {
        //        var origin = await _context.GetAsync(line.UomId);
        //        if (origin is null)
        //            return BadRequest(new { message = $"Could not resolve origin for box {line.Uom.Barcode}|تعذر تحديد أصل الصندوق {line.Uom.Barcode}" });
        //        existingOrigins.Add((line.Id, origin));
        //    }
        //    if (existingOrigins.Count == 0)
        //        return BadRequest(new { message = "Order has no lines to compare against|الأمر لا يحتوي على سطور للمقارنة" });

        //    var acceptedLineIds = new HashSet<int>();
        //    var newLineUoms = new List<(int UomId, decimal Quantity)>();

        //    foreach (var uomId in scanned)
        //    {
        //        var existingLine = transfer.Lines.FirstOrDefault(l => l.UomId == uomId);
        //        if (existingLine is not null) { acceptedLineIds.Add(existingLine.Id); continue; }

        //        var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == uomId);
        //        if (box is null)
        //            return BadRequest(new { message = $"Box {uomId} does not exist|الصندوق {uomId} غير موجود" });

        //        var origin = await _context.GetAsync(uomId);
        //        if (origin is null)
        //            return BadRequest(new { message = $"Could not resolve origin for box {box.Barcode}|تعذر تحديد أصل الصندوق {box.Barcode}" });

        //        var matches = existingOrigins.Any(e =>
        //            e.Origin.SupplierId == origin.SupplierId
        //            && e.Origin.MemoRWInId == origin.MemoRWInId
        //            && e.Origin.MaterialId == origin.MaterialId);

        //        if (!matches)
        //            return BadRequest(new { message = $"Box {box.Barcode} does not match the supplier/memo/material of any line on this order|الصندوق {box.Barcode} لا يطابق المورد/المذكرة/المادة لأي سطر في هذا الأمر" });

        //        newLineUoms.Add((uomId, box.Quantity));
        //    }

        //    var finalLines = transfer.Lines
        //        .Where(l => acceptedLineIds.Contains(l.Id))
        //        .Select(l => (l.UomId, l.Quantity))
        //        .Concat(newLineUoms)
        //        .ToList();

        //    try
        //    {
        //        await _transfer.SetLinesAsync(transfer.Id, finalLines);
        //        await _transfer.FinishAsync(transfer.Id, finalLines.Select(l => l.UomId));
        //    }
        //    catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        //    await _audit.LogAsync(User, "FinishPreparingOrder",
        //        $"Finished preparing order '{order.Number}' (Id: {order.Id}, moved {finalLines.Count} box(es))",
        //        HttpContext.Connection.RemoteIpAddress?.ToString());

        //    return Ok(await ToResponseDto(order.Id));
        //}

        [HttpGet("{id}/candidates")]
        public async Task<IActionResult> Candidates(int id)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null || order.TransferOrderId is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });
            return Ok(await _transfer.GetCandidatesAsync(order.TransferOrderId.Value));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.PreparingOrders
                .Include(o => o.Protocol)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom)
                .OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);

            var totalCount = await query.CountAsync();
            var orders = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<PreparingOrderResponseDto>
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
            var exists = await _context.PreparingOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin, Technical, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.PreparingOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivatePreparingOrder" : "DeactivatePreparingOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} preparing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Preparing order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر التجهيز {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.PreparingOrders
                .Include(o => o.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });

            if (order.TransferOrder is not null
                && order.TransferOrder.Status is not (TransferOrderStatuses.New or TransferOrderStatuses.Cancelled))
                return Conflict(new { message = "Cannot delete: transfer order has already been Done or Executed|لا يمكن الحذف: أمر التحويل تم بالفعل أو نُفّذ" });

            _context.PreparingOrders.Remove(order);
            if (order.TransferOrder is not null) _context.TransferOrders.Remove(order.TransferOrder);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(order);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PreparingOrderDone, order.Id);

            await _audit.LogAsync(User, "DeletePreparingOrder",
                $"Deleted preparing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Preparing order deleted successfully|تم حذف أمر التجهيز بنجاح" });
        }

        // ---------------------------------------------------------------
        // Step completion — one box per call
        // ---------------------------------------------------------------

        [HttpPost("{id}/complete-washing")]
        public async Task<IActionResult> CompleteWashing(int id, WashingReportDto dto) =>
            await AdvanceWashingAsync(id, dto);

        [HttpPost("{id}/complete-purification")]
        public async Task<IActionResult> CompletePurification(int id, PurificationReportDto dto) =>
            await AdvancePurificationAsync(id, dto);

        [HttpPost("{id}/complete-sterilization")]
        public async Task<IActionResult> CompleteSterilization(int id, SterilizationReportDto dto) =>
            await AdvanceSterilizationAsync(id, dto);

        [HttpPost("{id}/complete-drying")]
        public async Task<IActionResult> CompleteDrying(int id, DryingReportDto dto) =>
            await AdvanceDryingAsync(id, dto);
        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";



        private async Task<IActionResult> AdvanceWashingAsync(int orderId, WashingReportDto dto) =>
    await AdvanceBoxCoreAsync(orderId, LocationIds.VirtualWashing, dto.UomId, dto.BeforeWeight, dto.AfterWeight, dto.LossPercentage, "Washing", async (order, box, move, userId) =>
    {
        if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId))
            throw new InvalidOperationException("Worker does not exist|العامل غير موجود");

        _context.WashingReports.Add(new WashingReport
        {
            PreparingOrderId = order.Id,
            UomId = box.Id,
            StockMoveId = move.Id,
            BeforeWeight = dto.BeforeWeight,
            AfterWeight = dto.AfterWeight,
            LossPercentage = ComputeLoss(dto.BeforeWeight, dto.AfterWeight),
            Impurities = dto.Impurities,
            Temperature = dto.Temperature,
            HumidityPercentage = dto.HumidityPercentage,
            WorkerId = dto.WorkerId,
            Notes = dto.Notes,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
    });

        private async Task<IActionResult> AdvancePurificationAsync(int orderId, PurificationReportDto dto) =>
            await AdvanceBoxCoreAsync(orderId, LocationIds.VirtualPurification, dto.UomId, dto.BeforeWeight, dto.AfterWeight, dto.LossPercentage, "Purification", async (order, box, move, userId) =>
            {
                if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId))
                    throw new InvalidOperationException("Worker does not exist|العامل غير موجود");

                _context.PurificationReports.Add(new PurificationReport
                {
                    PreparingOrderId = order.Id,
                    UomId = box.Id,
                    StockMoveId = move.Id,
                    BeforeWeight = dto.BeforeWeight,
                    AfterWeight = dto.AfterWeight,
                    LossPercentage = ComputeLoss(dto.BeforeWeight, dto.AfterWeight),
                    TheoreticalImpurityWeight = dto.TheoreticalImpurityWeight,
                    PracticalImpurityWeight = dto.PracticalImpurityWeight,
                    WorkerId = dto.WorkerId,
                    Notes = dto.Notes,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
            });

        private async Task<IActionResult> AdvanceDryingAsync(int orderId, DryingReportDto dto) =>
            await AdvanceBoxCoreAsync(orderId, LocationIds.VirtualDrying, dto.UomId, dto.BeforeWeight, dto.AfterWeight, dto.LossPercentage, "Drying", async (order, box, move, userId) =>
            {
                var protocol = await _context.Protocols
                    .Include(p => p.StepType)
                    .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId!.Value);
                if (protocol is null || !protocol.IsActive)
                    throw new InvalidOperationException("Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط");
                if (!DryingStepType.Matches(protocol.StepType))
                    throw new InvalidOperationException("Protocol is not a drying protocol|البروتوكول ليس بروتوكول تجفيف");

                var sample = await _context.Samples.FirstOrDefaultAsync(s => s.Id == dto.SampleId);
                if (sample is null) throw new InvalidOperationException("Sample does not exist|العينة غير موجود");
                if (sample.SampleType != SampleTypes.Preparing) throw new InvalidOperationException("Sample is not a preparing sample|العينة ليست عينة تجهيز");
                if (sample.UomId != box.Id) throw new InvalidOperationException("Sample does not belong to this box|العينة لا تنتمي إلى هذا الصندوق");
                if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId)) throw new InvalidOperationException("Worker does not exist|العامل غير موجود");

                _context.DryingReports.Add(new DryingReport
                {
                    PreparingOrderId = order.Id,
                    UomId = box.Id,
                    StockMoveId = move.Id,
                    BeforeWeight = dto.BeforeWeight,
                    AfterWeight = dto.AfterWeight,
                    LossPercentage = ComputeLoss(dto.BeforeWeight, dto.AfterWeight),
                    HumidityBeforePercentage = dto.HumidityBeforePercentage,
                    HumidityAfterPercentage = dto.HumidityAfterPercentage,
                    Duration = dto.Duration,
                    ProtocolId = protocol.Id,             // ← replaces DryingKind
                    Temperature = dto.Temperature,
                    SampleId = dto.SampleId,
                    WorkerId = dto.WorkerId,
                    Notes = dto.Notes,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
            });

        private async Task<IActionResult> AdvanceSterilizationAsync(int orderId, SterilizationReportDto dto) =>
           await AdvanceBoxCoreAsync(orderId, LocationIds.VirtualSterilization, dto.UomId, dto.BeforeWeight, dto.AfterWeight, dto.LossPercentage, "Sterilization", async (order, box, move, userId) =>
           {
               var protocol = await _context.Protocols
                   .Include(p => p.StepType)
                   .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId!.Value);
               if (protocol is null || !protocol.IsActive)
                   throw new InvalidOperationException("Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط");
               if (!SterilizationStepType.Matches(protocol.StepType))
                   throw new InvalidOperationException("Protocol is not a sterilization protocol|البروتوكول ليس بروتوكول تعقيم");

               var sample = await _context.Samples.FirstOrDefaultAsync(s => s.Id == dto.SampleId);
               if (sample is null) throw new InvalidOperationException("Sample does not exist|العينة غير موجود");
               if (sample.SampleType != SampleTypes.Preparing) throw new InvalidOperationException("Sample is not a preparing sample|العينة ليست عينة تجهيز");
               if (sample.UomId != box.Id) throw new InvalidOperationException("Sample does not belong to this box|العينة لا تنتمي إلى هذا الصندوق");
               if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId)) throw new InvalidOperationException("Worker does not exist|العامل غير موجود");

               _context.SterilizationReports.Add(new SterilizationReport
               {
                   PreparingOrderId = order.Id,
                   UomId = box.Id,
                   StockMoveId = move.Id,
                   BeforeWeight = dto.BeforeWeight,
                   AfterWeight = dto.AfterWeight,
                   LossPercentage = ComputeLoss(dto.BeforeWeight, dto.AfterWeight),
                   Duration = dto.Duration,
                   Wavelength = dto.Wavelength,
                   Thickness = dto.Thickness,
                   Speed = dto.Speed,
                   Temperature = dto.Temperature,
                   HumidityPercentage = dto.HumidityPercentage,
                   ProtocolId = protocol.Id,             // ← new field
                   SampleId = dto.SampleId,
                   WorkerId = dto.WorkerId,
                   Notes = dto.Notes,
                   UserId = userId,
                   CreatedAt = DateTime.UtcNow
               });
           });

        private static decimal ComputeLoss(decimal before, decimal after) =>
    before <= 0 ? 0m : Math.Round((before - after) / before * 100m, 2);

        //private async Task<IActionResult> AdvanceBoxCoreAsync(
        //    int preparingOrderId,
        //    int expectedCurrentLocationId,
        //    int uomId,
        //    decimal beforeWeight,
        //    decimal afterWeight,
        //    decimal lossPercentageFromClient,
        //    string stepNameEn,
        //    Func<PreparingOrder, UOM, StockMove, string, Task> writeReportAsync)
        //{
        //    var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == preparingOrderId);
        //    if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });
        //    if (order.CompletedAt.HasValue) return BadRequest(new { message = "Preparing order is already completed|أمر التجهيز مكتمل بالفعل" });

        //    var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == uomId);
        //    if (box is null) return NotFound(new { message = "Box not found|Box غير موجود" });
        //    if (box.LocationId != expectedCurrentLocationId)
        //        return Conflict(new { message = $"Box is not in the {stepNameEn} step|الصندوق ليس في خطوة {stepNameEn}" });
        //    if (beforeWeight != box.Quantity)
        //        return BadRequest(new { message = $"Before weight {beforeWeight} does not match box quantity {box.Quantity}|الوزن قبل {beforeWeight} لا يطابق كمية الصندوق {box.Quantity}" });
        //    if (afterWeight > beforeWeight)
        //        return BadRequest(new { message = "After weight cannot exceed before weight|لا يمكن أن يتجاوز وزن ما بعد عن وزن ما قبل" });

        //    var computedLoss = ComputeLoss(beforeWeight, afterWeight);
        //    var clientLoss = Math.Round(lossPercentageFromClient, 2);
        //    if (clientLoss != computedLoss)
        //        return BadRequest(new { message = $"Loss percentage {clientLoss} does not match computed {computedLoss}|نسبة الفاقد {clientLoss} لا تطابق النسبة المحسوبة {computedLoss}" });

        //    var protocolLocations = await _context.GetProtocolLocationsAsync(order.ProtocolId);
        //    if (protocolLocations.Count == 0)
        //        return BadRequest(new { message = "Protocol has no steps configured|البروتوكول لا يحتوي على خطوات مُعدة" });

        //    int nextLocationId;
        //    bool isLastStep;
        //    try
        //    {
        //        var idx = PreparingStepResolver.GetCurrentStepIndex(protocolLocations, expectedCurrentLocationId);
        //        if (idx < 0) return BadRequest(new { message = "Current step is not part of this protocol|الخطوة الحالية ليست جزءاً من هذا البروتوكول" });
        //        isLastStep = idx == protocolLocations.Count - 1;
        //        nextLocationId = await _context.GetNextDestinationAsync(protocolLocations, expectedCurrentLocationId);
        //    }
        //    catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }

        //    var userId = CurrentUserId();

        //    await using var tx = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        await _context.ApplyLossAsync(box, afterWeight, $"{stepNameEn} loss", userId);
        //        await _context.SaveChangesAsync();

        //        var fromLocationId = box.LocationId;
        //        var fromShelfId = box.ShelfId;
        //        box.LocationId = nextLocationId;
        //        box.ShelfId = null;

        //        var move = new StockMove
        //        {
        //            UomId = box.Id,
        //            FromLocationId = fromLocationId,
        //            ToLocationId = nextLocationId,
        //            FromShelfId = fromShelfId,
        //            ToShelfId = null,
        //            Quantity = box.Quantity,
        //            MoveType = StockMoveTypes.Manual,
        //            SourceType = StockMoveSources.PreparingStep,
        //            SourceId = order.Id,
        //            Reason = $"{stepNameEn} completed",
        //            MoveDate = DateTime.UtcNow,
        //            UserId = userId
        //        };
        //        _context.StockMoves.Add(move);
        //        await _context.SaveChangesAsync();

        //        await writeReportAsync(order, box, move, userId);

        //        await TryCompleteOrderAsync(order);
        //        await _context.SaveChangesAsync();
        //        await tx.CommitAsync();

        //        await _audit.LogAsync(User, $"Complete{stepNameEn}Step",
        //            $"Completed {stepNameEn} for box '{box.Barcode}' in preparing order '{order.Number}' (OrderId: {order.Id}, UomId: {box.Id})",
        //            HttpContext.Connection.RemoteIpAddress?.ToString());

        //        if (isLastStep)
        //        {
        //            await _notifications.NotifyAsync(
        //                "Warehouse",
        //                $"Box {box.Barcode} moved to I2 Accepted; put it away",
        //                NotificationRelatedTypes.BoxNeedsPutAway,
        //                relatedId: box.Id);
        //            await _context.SaveChangesAsync();
        //        }

        //        return Ok(await ToResponseDto(order.Id));
        //    }
        //    catch
        //    {
        //        await tx.RollbackAsync();
        //        throw;
        //    }
        //}
        private async Task<IActionResult> AdvanceBoxCoreAsync(
    int preparingOrderId,
    int expectedCurrentLocationId,
    int uomId,
    decimal beforeWeight,
    decimal afterWeight,
    decimal lossPercentageFromClient,
    string stepNameEn,
    Func<PreparingOrder, UOM, StockMove, string, Task> writeReportAsync)
        {
            var order = await _context.PreparingOrders.FirstOrDefaultAsync(o => o.Id == preparingOrderId);
            if (order is null) return NotFound(new { message = "Preparing order not found|أمر التجهيز غير موجود" });
            if (order.CompletedAt.HasValue) return BadRequest(new { message = "Preparing order is already completed|أمر التجهيز مكتمل بالفعل" });

            var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == uomId);
            if (box is null) return NotFound(new { message = "Box not found|Box غير موجود" });
            if (box.LocationId != expectedCurrentLocationId)
                return Conflict(new { message = $"Box is not in the {stepNameEn} step|الصندوق ليس في خطوة {stepNameEn}" });
            if (beforeWeight != box.Quantity)
                return BadRequest(new { message = $"Before weight {beforeWeight} does not match box quantity {box.Quantity}|الوزن قبل {beforeWeight} لا يطابق كمية الصندوق {box.Quantity}" });
            if (afterWeight > beforeWeight)
                return BadRequest(new { message = "After weight cannot exceed before weight|لا يمكن أن يتجاوز وزن ما بعد عن وزن ما قبل" });

            var computedLoss = ComputeLoss(beforeWeight, afterWeight);
            var clientLoss = Math.Round(lossPercentageFromClient, 2);
            if (clientLoss != computedLoss)
                return BadRequest(new { message = $"Loss percentage {clientLoss} does not match computed {computedLoss}|نسبة الفاقد {clientLoss} لا تطابق النسبة المحسوبة {computedLoss}" });

            var protocolLocations = await _context.GetProtocolLocationsAsync(order.ProtocolId);
            if (protocolLocations.Count == 0)
                return BadRequest(new { message = "Protocol has no steps configured|البروتوكول لا يحتوي على خطوات مُعدة" });

            int nextLocationId;
            bool isLastStep;
            string? nextStepNameEn = null;
            string? nextStepNameAr = null;
            try
            {
                var idx = PreparingStepResolver.GetCurrentStepIndex(protocolLocations, expectedCurrentLocationId);
                if (idx < 0) return BadRequest(new { message = "Current step is not part of this protocol|الخطوة الحالية ليست جزءاً من هذا البروتوكول" });
                isLastStep = idx == protocolLocations.Count - 1;
                nextLocationId = await _context.GetNextDestinationAsync(protocolLocations, expectedCurrentLocationId);
                if (!isLastStep)
                {
                    var nextLoc = protocolLocations.FirstOrDefault(l => l.Id == nextLocationId);
                    nextStepNameEn = nextLoc?.NameEn;
                    nextStepNameAr = nextLoc?.NameAr;
                }
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            var userId = CurrentUserId();

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.ApplyLossAsync(box, afterWeight, $"{stepNameEn} loss", userId);
                await _context.SaveChangesAsync();

                var fromLocationId = box.LocationId;
                var fromShelfId = box.ShelfId;
                box.LocationId = nextLocationId;
                box.ShelfId = null;

                var move = new StockMove
                {
                    UomId = box.Id,
                    FromLocationId = fromLocationId,
                    ToLocationId = nextLocationId,
                    FromShelfId = fromShelfId,
                    ToShelfId = null,
                    Quantity = box.Quantity,
                    MoveType = StockMoveTypes.Manual,
                    SourceType = StockMoveSources.PreparingStep,
                    SourceId = order.Id,
                    Reason = $"{stepNameEn} completed",
                    MoveDate = DateTime.UtcNow,
                    UserId = userId
                };
                _context.StockMoves.Add(move);
                await _context.SaveChangesAsync();

                await writeReportAsync(order, box, move, userId);

                await TryCompleteOrderAsync(order);
                await _context.SaveChangesAsync();

                if (!isLastStep && nextStepNameEn is not null)
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Production" },
                        $"Preparing order {order.Number}: box {box.Barcode} moved to {nextStepNameEn} — ready to process|أمر التجهيز {order.Number}: الصندوق {box.Barcode} انتقل إلى {nextStepNameAr ?? nextStepNameEn} — جاهز للمعالجة",
                        NotificationRelatedTypes.PreparingStepReady,
                        relatedId: order.Id,
                        type: NotificationKinds.Info);
                    await _context.SaveChangesAsync();
                }

                await tx.CommitAsync();

                await _audit.LogAsync(User, $"Complete{stepNameEn}Step",
                    $"Completed {stepNameEn} for box '{box.Barcode}' in preparing order '{order.Number}' (OrderId: {order.Id}, UomId: {box.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                if (isLastStep)
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Warehouse", "Warehouse Keeper" },
                        $"Box {box.Barcode} moved to I2 Accepted; put it away|تم نقل الصندوق {box.Barcode} إلى مقبول I2؛ قم بوضعه على الرف",
                        NotificationRelatedTypes.BoxNeedsPutAway,
                        relatedId: box.Id,
                        type: NotificationKinds.Action);
                    await _context.SaveChangesAsync();
                }

                return Ok(await ToResponseDto(order.Id));
            }
            catch (InvalidOperationException ex)
            {
                await tx.RollbackAsync();
                return BadRequest(new { message = ex.Message });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
        private async Task TryCompleteOrderAsync(PreparingOrder order)
        {
            if (order.TransferOrderId is null) return;
            if (order.CompletedAt.HasValue) return;

            var firstTransfer = await _context.TransferOrders
                .Include(t => t.Lines)
                .FirstOrDefaultAsync(t => t.Id == order.TransferOrderId.Value);
            if (firstTransfer is null) return;

            var initialBoxIds = firstTransfer.Lines.Select(l => l.UomId).ToList();
            if (initialBoxIds.Count == 0) return;

            var i2Acc = await _context.Locations
                .FirstOrDefaultAsync(l => l.InventoryId == InventoryIds.Preparing && l.Zone == InventoryZones.Accepted);
            if (i2Acc is null) return;

            var boxLocations = await _context.UOMs
                .Where(u => initialBoxIds.Contains(u.Id))
                .Select(u => u.LocationId)
                .ToListAsync();

            var anyNotDone = boxLocations.Any(loc => loc != i2Acc.Id && loc != LocationIds.Scrap);

            if (!anyNotDone)
                order.CompletedAt = DateTime.UtcNow;
        }

        private async Task<PreparingOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.PreparingOrders
                .Include(o => o.Protocol)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(l => l.Inventory)
                .Include(o => o.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom).ThenInclude(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .FirstAsync(o => o.Id == id);

            var dto = ToDto(order);

            var protocolLocations = await _context.GetProtocolLocationsAsync(order.ProtocolId);
            dto.Steps = protocolLocations.Select((l, i) => new PreparingStepInfoDto
            {
                OrderIndex = i,
                VirtualLocationId = l.Id,
                VirtualLocationCode = l.Code,
                VirtualLocationNameEn = l.NameEn,
                VirtualLocationNameAr = l.NameAr
            }).ToList();

            if (dto.TransferOrder is not null)
            {
                foreach (var line in dto.TransferOrder.Lines)
                {
                    var origin = await _context.GetAsync(line.UomId);
                    if (origin is null) continue;
                    line.SupplierId = origin.SupplierId;
                    line.SupplierNumber = origin.SupplierNumber;
                    line.SupplierNameEn = origin.SupplierNameEn;
                    line.SupplierNameAr = origin.SupplierNameAr;
                    line.MemoRWInId = origin.MemoRWInId;
                    line.MemoRWInNumber = origin.MemoRWInNumber;
                }
            }

            dto.WashingReports = await _context.WashingReports
                .Where(r => r.PreparingOrderId == order.Id)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => new WashingReportResponseDto
                {
                    Id = r.Id,
                    PreparingOrderId = r.PreparingOrderId,
                    PreparingOrderNumber = order.Number,
                    UomId = r.UomId,
                    UomBarcode = r.Uom.Barcode,
                    StockMoveId = r.StockMoveId,
                    BeforeWeight = r.BeforeWeight,
                    AfterWeight = r.AfterWeight,
                    LossPercentage = r.LossPercentage,
                    Impurities = r.Impurities,
                    Temperature = r.Temperature,
                    HumidityPercentage = r.HumidityPercentage,
                    WorkerId = r.WorkerId,
                    WorkerNumber = r.Worker.WorkerNumber,
                    WorkerNameEn = r.Worker.NameEn,
                    WorkerNameAr = r.Worker.NameAr,
                    Notes = r.Notes,
                    UserId = r.UserId,
                    CreatedAt = r.CreatedAt
                }).ToListAsync();

            dto.PurificationReports = await _context.PurificationReports
                .Where(r => r.PreparingOrderId == order.Id)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => new PurificationReportResponseDto
                {
                    Id = r.Id,
                    PreparingOrderId = r.PreparingOrderId,
                    PreparingOrderNumber = order.Number,
                    UomId = r.UomId,
                    UomBarcode = r.Uom.Barcode,
                    StockMoveId = r.StockMoveId,
                    BeforeWeight = r.BeforeWeight,
                    AfterWeight = r.AfterWeight,
                    LossPercentage = r.LossPercentage,
                    TheoreticalImpurityWeight = r.TheoreticalImpurityWeight,
                    PracticalImpurityWeight = r.PracticalImpurityWeight,
                    WorkerId = r.WorkerId,
                    WorkerNumber = r.Worker.WorkerNumber,
                    WorkerNameEn = r.Worker.NameEn,
                    WorkerNameAr = r.Worker.NameAr,
                    Notes = r.Notes,
                    UserId = r.UserId,
                    CreatedAt = r.CreatedAt
                }).ToListAsync();

            dto.DryingReports = await _context.DryingReports
                .Where(r => r.PreparingOrderId == order.Id)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => new DryingReportResponseDto
                {
                    Id = r.Id,
                    PreparingOrderId = r.PreparingOrderId,
                    PreparingOrderNumber = order.Number,
                    UomId = r.UomId,
                    UomBarcode = r.Uom.Barcode,
                    StockMoveId = r.StockMoveId,
                    BeforeWeight = r.BeforeWeight,
                    AfterWeight = r.AfterWeight,
                    LossPercentage = r.LossPercentage,
                    HumidityBeforePercentage = r.HumidityBeforePercentage,
                    HumidityAfterPercentage = r.HumidityAfterPercentage,
                    Duration = r.Duration,
                    ProtocolId = r.ProtocolId,
                    ProtocolNumber = r.Protocol != null ? r.Protocol.ProtocolNumber : null,
                    ProtocolNameEn = r.Protocol != null ? r.Protocol.NameEn : null,
                    ProtocolNameAr = r.Protocol != null ? r.Protocol.NameAr : null,
                    Temperature = r.Temperature,
                    SampleId = r.SampleId,
                    SampleNumber = r.Sample.Number,
                    WorkerId = r.WorkerId,
                    WorkerNumber = r.Worker.WorkerNumber,
                    WorkerNameEn = r.Worker.NameEn,
                    WorkerNameAr = r.Worker.NameAr,
                    Notes = r.Notes,
                    UserId = r.UserId,
                    CreatedAt = r.CreatedAt
                }).ToListAsync();

            dto.SterilizationReports = await _context.SterilizationReports
                .Where(r => r.PreparingOrderId == order.Id)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => new SterilizationReportResponseDto
                {
                    Id = r.Id,
                    PreparingOrderId = r.PreparingOrderId,
                    PreparingOrderNumber = order.Number,
                    UomId = r.UomId,
                    UomBarcode = r.Uom.Barcode,
                    StockMoveId = r.StockMoveId,
                    BeforeWeight = r.BeforeWeight,
                    AfterWeight = r.AfterWeight,
                    LossPercentage = r.LossPercentage,
                    Duration = r.Duration,
                    Wavelength = r.Wavelength,
                    Thickness = r.Thickness,
                    Speed = r.Speed,
                    Temperature = r.Temperature,
                    HumidityPercentage = r.HumidityPercentage,
                    ProtocolId = r.ProtocolId,
                    ProtocolNumber = r.Protocol != null ? r.Protocol.ProtocolNumber : null,
                    ProtocolNameEn = r.Protocol != null ? r.Protocol.NameEn : null,
                    ProtocolNameAr = r.Protocol != null ? r.Protocol.NameAr : null,
                    SampleId = r.SampleId,
                    SampleNumber = r.Sample.Number,
                    WorkerId = r.WorkerId,
                    WorkerNumber = r.Worker.WorkerNumber,
                    WorkerNameEn = r.Worker.NameEn,
                    WorkerNameAr = r.Worker.NameAr,
                    Notes = r.Notes,
                    UserId = r.UserId,
                    CreatedAt = r.CreatedAt
                }).ToListAsync();

            if (dto.TransferOrder is not null)
            {
                var initialBoxIds = dto.TransferOrder.Lines.Select(l => l.UomId).ToList();

                if (initialBoxIds.Count > 0)
                {
                    var scrapChildren = await _context.UOMs
                        .Where(u => u.LocationId == LocationIds.Scrap
                                    && u.ParentUomId != null
                                    && initialBoxIds.Contains(u.ParentUomId!.Value))
                        .Select(u => new
                        {
                            u.Id,
                            u.Barcode,
                            u.ParentUomId,
                            ParentBarcode = u.Parent!.Barcode,
                            u.Quantity
                        })
                        .ToListAsync();

                    if (scrapChildren.Count > 0)
                    {
                        var childIds = scrapChildren.Select(c => c.Id).ToList();

                        var moves = await _context.StockMoves
                            .Where(m => childIds.Contains(m.UomId) && m.ToLocationId == LocationIds.Scrap)
                            .ToListAsync();

                        var latestMoveByChild = moves
                            .GroupBy(m => m.UomId)
                            .ToDictionary(
                                g => g.Key,
                                g => g.OrderByDescending(m => m.MoveDate).ThenByDescending(m => m.Id).First());

                        var locationIds = latestMoveByChild.Values.Select(m => m.FromLocationId).Distinct().ToList();
                        var locations = await _context.Locations
                            .Where(l => locationIds.Contains(l.Id))
                            .ToDictionaryAsync(l => l.Id);

                        dto.Scrap = scrapChildren.Select(c =>
                        {
                            latestMoveByChild.TryGetValue(c.Id, out var move);
                            Location? loc = null;
                            if (move is not null) locations.TryGetValue(move.FromLocationId, out loc);

                            return new PreparingOrderScrapDto
                            {
                                UomId = c.Id,
                                UomBarcode = c.Barcode,
                                ParentUomId = c.ParentUomId,
                                ParentUomBarcode = c.ParentBarcode,
                                Quantity = c.Quantity,
                                StepLocationId = move?.FromLocationId ?? 0,
                                StepLocationCode = loc?.Code ?? string.Empty,
                                StepLocationNameEn = loc?.NameEn ?? string.Empty,
                                StepLocationNameAr = loc?.NameAr ?? string.Empty,
                                CreatedAt = move?.MoveDate ?? DateTime.UtcNow
                            };
                        }).ToList();
                    }
                }
            }

            return dto;
        }

        private static PreparingOrderResponseDto ToDto(PreparingOrder o)
        {
            return new PreparingOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                ProtocolId = o.ProtocolId,
                ProtocolNumber = o.Protocol?.ProtocolNumber ?? string.Empty,
                ProtocolNameEn = o.Protocol?.NameEn ?? string.Empty,
                ProtocolNameAr = o.Protocol?.NameAr ?? string.Empty,
                Notes = o.Notes,
                IsActive = o.IsActive,
                IsCompleted = o.CompletedAt.HasValue,
                CompletedAt = o.CompletedAt,
                TransferOrder = o.TransferOrder is null ? null : ToTransferDto(o.TransferOrder)
            };
        }

        private static TransferOrderResponseDto ToTransferDto(TransferOrder t)
        {
            var (statusAr, statusEn) = t.Status.GetBilingualNames();
            return new TransferOrderResponseDto
            {
                Id = t.Id,
                FromLocationId = t.FromLocationId,
                FromLocationCode = t.FromLocation?.Code ?? string.Empty,
                ToLocationId = t.ToLocationId,
                ToLocationCode = t.ToLocation?.Code ?? string.Empty,
                MaterialId = t.MaterialId,
                MaterialNumber = t.Material?.MaterialNumber ?? string.Empty,
                MaterialNameEn = t.Material?.NameEn ?? string.Empty,
                MaterialNameAr = t.Material?.NameAr ?? string.Empty,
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
                    ShelfId = l.Uom?.ShelfId,
                    ShelfLabel = l.Uom?.Shelf is null ? null : Label(l.Uom.Shelf)
                }).ToList()
            };
        }

        private static string Label(Shelf s) =>
            $"{s.Location.Inventory!.Code}-{(s.Location.Zone switch { InventoryZones.Quarantine => "A", InventoryZones.Accepted => "B", _ => "C" })}{s.Number}";
    }
}