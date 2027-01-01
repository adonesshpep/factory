using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.Responses;
using neotonic.Models;
using neotonic.Services;

namespace neotonic.Controllers
{
    [Route("api/memorwins")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class MemoRWInController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        private readonly INotificationService _notifications;

        public MemoRWInController(AppDbContext context, IAuditLogService auditLogService, INotificationService notifications)
        {
            _context = context;
            _auditLogService = auditLogService;
            _notifications = notifications;
        }

        // ============================================================
        // Header CRUD
        // ============================================================

        [Authorize(Roles = "Admin, Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateMemoRWInDto dto)
        {
            var po = await _context.PurchaseOrders.FindAsync(dto.PurchaseOrderId);
            if (po is null || !po.IsActive)
                return BadRequest(new { message = "Purchase order does not exist or is inactive|أمر الشراء غير موجود أو غير نشط" });

            var worker = await _context.Workers.FindAsync(dto.WorkerId);
            if (worker is null || !worker.IsActive)
                return BadRequest(new { message = "Worker does not exist or is inactive|العامل غير موجود أو غير نشط" });

            var memo = new MemoRWIn
            {
                MemoDate = dto.MemoDate ?? DateTime.UtcNow,
                PurchaseOrderId = po.Id,
                WorkerId = worker.Id,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            };

            try { _context.MemoRWIns.Add(memo); await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A memo with this number already exists|مذكرة بهذا الرقم موجودة بالفعل" });
            }

            // D6: Warehouse + Warehouse Keeper Action task to add received boxes to this memo.
            await _notifications.NotifyRolesAsync(
                new[] { "Warehouse", "Warehouse Keeper" },
                $"Goods receipt memo {memo.Number} created for PO {po.Number}; add received boxes|تم إنشاء مذكرة استلام البضاعة {memo.Number} لأمر الشراء {po.Number}؛ قم بإضافة الصناديق المستلمة",
                NotificationRelatedTypes.MemoInNeedsDetails,
                relatedId: memo.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User, "CreateMemoRWIn",
                $"Created inbound raw memo '{memo.Number}' (Id: {memo.Id}, PO: {po.Id}, Worker: {worker.WorkerNumber})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(memo.Id));
        }

        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateMemoRWInDto dto)
        {
            var memo = await _context.MemoRWIns.FindAsync(id);
            if (memo is null) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });

            if (dto.MemoDate.HasValue) memo.MemoDate = dto.MemoDate.Value;

            if (dto.PurchaseOrderId.HasValue)
            {
                var po = await _context.PurchaseOrders.FindAsync(dto.PurchaseOrderId.Value);
                if (po is null || !po.IsActive)
                    return BadRequest(new { message = "Purchase order does not exist or is inactive|أمر الشراء غير موجود أو غير نشط" });
                memo.PurchaseOrderId = po.Id;
            }

            if (dto.WorkerId.HasValue)
            {
                var worker = await _context.Workers.FindAsync(dto.WorkerId.Value);
                if (worker is null || !worker.IsActive)
                    return BadRequest(new { message = "Worker does not exist or is inactive|العامل غير موجود أو غير نشط" });
                memo.WorkerId = worker.Id;
            }

            if (dto.Notes != null)
                memo.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User, "UpdateMemoRWIn",
                $"Updated inbound raw memo (Id: {memo.Id}, Number: {memo.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(memo.Id));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.MemoRWIns
                .Include(m => m.PurchaseOrder)
                .Include(m => m.Worker)
                .OrderByDescending(m => m.MemoDate).ThenByDescending(m => m.Id);

            var totalCount = await query.CountAsync();
            var memos = await query.Skip((page - 1) * pageSize).Take(pageSize)
                .Select(m => new MemoRWInResponseDto
                {
                    Id = m.Id,
                    Number = m.Number,
                    MemoDate = m.MemoDate,
                    PurchaseOrderId = m.PurchaseOrderId,
                    PurchaseOrderNumber = m.PurchaseOrder.Number,
                    WorkerId = m.WorkerId,
                    WorkerNumber = m.Worker.WorkerNumber,
                    WorkerNameEn = m.Worker.NameEn,
                    WorkerNameAr = m.Worker.NameAr,
                    MaterialId = m.PurchaseOrder.ContractReview.RFQ.MaterialId,
                    MaterialNumber = m.PurchaseOrder.ContractReview.RFQ.Material.MaterialNumber,
                    MaterialNameEn = m.PurchaseOrder.ContractReview.RFQ.Material.NameEn,
                    MaterialNameAr = m.PurchaseOrder.ContractReview.RFQ.Material.NameAr,
                    Notes = m.Notes,
                    IsActive = m.IsActive
                }).ToListAsync();

            return Ok(new PagedResultDto<MemoRWInResponseDto>
            {
                Items = memos,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.MemoRWIns.AnyAsync(m => m.Id == id);
            if (!exists) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin, Technical, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var memo = await _context.MemoRWIns.FindAsync(id);
            if (memo is null) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });

            memo.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            if (!dto.IsActive)
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MemoInNeedsDetails, memo.Id);

            await _auditLogService.LogAsync(
                User, dto.IsActive ? "ActivateMemoRWIn" : "DeactivateMemoRWIn",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} inbound raw memo '{memo.Number}' (Id: {memo.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Memo {(dto.IsActive ? "activated" : "deactivated")} successfully|المذكرة {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var memo = await _context.MemoRWIns.FindAsync(id);
            if (memo is null) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });

            _context.MemoRWIns.Remove(memo);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(memo);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MemoInNeedsDetails, memo.Id);

            await _auditLogService.LogAsync(
                User, "DeleteMemoRWIn",
                $"Deleted inbound raw memo '{memo.Number}' (Id: {memo.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Memo deleted successfully|تم حذف المذكرة بنجاح" });
        }

        // ============================================================
        // Details
        // ============================================================

        [Authorize(Roles = "Admin, Manager, Warehouse, Warehouse Keeper")]
        [HttpPost("{id}/details")]
        public async Task<IActionResult> AddDetail(int id, CreateMemoRWDetailDto dto)
        {
            var memo = await _context.MemoRWIns.FindAsync(id);
            if (memo is null) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });
            if (!memo.IsActive) return BadRequest(new { message = "Cannot add details to an inactive memo|لا يمكن إضافة تفاصيل إلى مذكرة غير نشطة" });

            var material = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.MaterialId);
            if (material is null || !material.IsActive)
                return BadRequest(new { message = "Material does not exist or is inactive|المادة غير موجود أو غير نشط" });

            // Filling materials are consumables — they bypass the receiving → quarantine → QA flow
            // and land directly at Filling Accepted.
            var isFilling = material.MaterialType.NameEn
                               .Contains("filling", StringComparison.OrdinalIgnoreCase)
                            || material.MaterialType.NameAr
                               .Contains("تعبئة", StringComparison.Ordinal);

            int destinationLocationId;
            if (isFilling)
            {
                destinationLocationId = LocationIds.FillingQuarantine;
            }
            else
            {
                if (material.MaterialType.FlowId is null)
                    return BadRequest(new { message = $"Material type '{material.MaterialType.NameEn}' has no flow configured|نوع المادة '{material.MaterialType.NameEn}' ليس لديه مسار مُعد" });

                var firstStep = await _context.FlowSteps
                    .Where(fs => fs.FlowId == material.MaterialType.FlowId.Value)
                    .OrderBy(fs => fs.OrderIndex)
                    .FirstOrDefaultAsync();
                if (firstStep is null)
                    return BadRequest(new { message = "Material type's flow has no steps|مسار نوع المادة لا يحتوي على خطوات" });

                destinationLocationId = firstStep.LocationId;
            }

            if (!long.TryParse(dto.Barcode.Trim(), out var parsedNumber) || parsedNumber <= 0)
                return BadRequest(new { message = "Barcode must be a positive numeric value|يجب أن يكون الباركود قيمة رقمية موجبة" });

            var rawBarcode = dto.Barcode.Trim();
            var barcode = rawBarcode.Length < 8 ? rawBarcode.PadLeft(8, '0') : rawBarcode;
            var barcodeExists = await _context.UOMs
                .AnyAsync(u => u.Kind == UOMKinds.Material && u.Barcode == barcode);
            if (barcodeExists) return Conflict(new { message = "A box with this barcode already exists|صندوق بهذا الباركود موجود بالفعل" });

            if (dto.ShelfId.HasValue)
            {
                var shelf = await _context.Shelves.FirstOrDefaultAsync(s => s.Id == dto.ShelfId.Value && s.IsActive);
                if (shelf is null) return BadRequest(new { message = "Shelf does not exist or is inactive|الرف غير موجود أو غير نشط" });
                if (shelf.LocationId != destinationLocationId)
                    return BadRequest(new { message = "Shelf does not belong to the receiving location|الرف لا ينتمي إلى موقع الاستلام" });
            }

            var nextNumber = (await _context.UOMs
              .Where(u => u.Kind == UOMKinds.Material)
              .Select(u => (long?)u.Number)
              .MaxAsync() ?? 0L) + 1;
            if (nextNumber != parsedNumber)
                return BadRequest(new { message = $"Barcode number must be the next sequential number: {nextNumber}|يجب أن يكون رقم الباركود هو الرقم التسلسلي التالي: {nextNumber}" });
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var box = new UOM
                {
                    Barcode = barcode,
                    Number = nextNumber,
                    Kind = UOMKinds.Material,
                    MaterialId = material.Id,
                    Quantity = dto.Quantity,
                    LocationId = destinationLocationId,
                    ShelfId = dto.ShelfId
                };
                _context.UOMs.Add(box);
                await _context.SaveChangesAsync();

                _context.StockMoves.Add(new StockMove
                {
                    UomId = box.Id,
                    FromLocationId = LocationIds.SupplierReturns,
                    ToLocationId = destinationLocationId,
                    FromShelfId = null,
                    ToShelfId = dto.ShelfId,
                    Quantity = box.Quantity,
                    MoveType = StockMoveTypes.Move,
                    SourceType = StockMoveSources.None,
                    SourceId = null,
                    Reason = null,
                    MoveDate = DateTime.UtcNow,
                    UserId = CurrentUserId()
                });

                var detail = new MemoRWDetail { MemoId = memo.Id, UomId = box.Id, Tear = dto.Tear };
                _context.MemoRWDetails.Add(detail);

                if (box.ShelfId is null)
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Warehouse", "Warehouse Keeper" },
                        $"Box {box.Barcode} received on memo {memo.Number} has no shelf; put it away|الصندوق {box.Barcode} المستلم في المذكرة {memo.Number} بدون رف؛ قم بوضعه على الرف",
                        NotificationRelatedTypes.BoxNeedsPutAway,
                        relatedId: box.Id,
                        type: NotificationKinds.Action);
                }

                // D6: First received box added to the memo -> close MemoInNeedsDetails task.
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MemoInNeedsDetails, memo.Id);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _auditLogService.LogAsync(
                    User, "AddMemoRWDetail",
                    $"Added box '{box.Barcode}' to memo '{memo.Number}' (MemoId: {memo.Id}, UomId: {box.Id}, Material: {material.MaterialNumber})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToDetailDto(detail.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A box with this barcode already exists|صندوق بهذا الباركود موجود بالفعل" });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        [Authorize(Roles = "Admin, Manager, Warehouse, Warehouse Keeper")]
        [HttpPut("details/{detailId}")]
        public async Task<IActionResult> UpdateDetail(int detailId, UpdateMemoRWDetailDto dto)
        {
            var detail = await _context.MemoRWDetails
                .Include(d => d.Memo)
                .Include(d => d.Uom).ThenInclude(u => u.Location)
                .FirstOrDefaultAsync(d => d.Id == detailId);
            if (detail is null) return NotFound(new { message = "Detail not found|التفصيل غير موجود" });

            if (!detail.Memo.IsActive)
                return BadRequest(new { message = "Cannot edit details of an inactive memo|لا يمكن تعديل تفاصيل مذكرة غير نشطة" });

            var guard = await CheckEditableAsync(detail.Uom);
            if (guard is not null) return Conflict(new { message = guard });

            if (dto.ShelfId.HasValue)
            {
                var shelf = await _context.Shelves.FirstOrDefaultAsync(s => s.Id == dto.ShelfId.Value && s.IsActive);
                if (shelf is null) return BadRequest(new { message = "Shelf does not exist or is inactive|الرف غير موجود أو غير نشط" });
                if (shelf.LocationId != detail.Uom.LocationId)
                    return BadRequest(new { message = "Shelf does not belong to the box's location|الرف لا ينتمي إلى موقع الصندوق" });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var shelfChanged = detail.Uom.ShelfId != dto.ShelfId;

                detail.Uom.Quantity = dto.Quantity;
                detail.Tear = dto.Tear;

                if (shelfChanged)
                {
                    var oldMove = await _context.StockMoves
                        .FirstOrDefaultAsync(m => m.UomId == detail.UomId);
                    if (oldMove is not null) _context.StockMoves.Remove(oldMove);

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = detail.UomId,
                        FromLocationId = LocationIds.SupplierReturns,
                        ToLocationId = detail.Uom.LocationId,
                        FromShelfId = detail.Uom.ShelfId,
                        ToShelfId = dto.ShelfId,
                        Quantity = dto.Quantity,
                        MoveType = StockMoveTypes.Move,
                        SourceType = StockMoveSources.None,
                        SourceId = null,
                        Reason = "Edit receiving detail",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });

                    detail.Uom.ShelfId = dto.ShelfId;
                }

                if (detail.Uom.ShelfId.HasValue)
                {
                    await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.BoxNeedsPutAway, detail.UomId);
                }
                else
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Warehouse", "Warehouse Keeper" },
                        $"Box {detail.Uom.Barcode} on memo {detail.Memo.Number} has no shelf; put it away|الصندوق {detail.Uom.Barcode} في المذكرة {detail.Memo.Number} بدون رف؛ قم بوضعه على الرف",
                        NotificationRelatedTypes.BoxNeedsPutAway,
                        relatedId: detail.UomId,
                        type: NotificationKinds.Action);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _auditLogService.LogAsync(
                    User, "UpdateMemoRWDetail",
                    $"Updated detail of memo '{detail.Memo.Number}' (DetailId: {detail.Id}, UomId: {detail.UomId}, Qty: {dto.Quantity}, Tear: {dto.Tear})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToDetailDto(detail.Id));
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("details/{detailId}")]
        public async Task<IActionResult> DeleteDetail(int detailId)
        {
            var detail = await _context.MemoRWDetails
                .Include(d => d.Memo)
                .Include(d => d.Uom)
                .FirstOrDefaultAsync(d => d.Id == detailId);
            if (detail is null) return NotFound(new { message = "Detail not found|التفصيل غير موجود" });

            var box = detail.Uom;

            if (!detail.Memo.IsActive)
                return BadRequest(new { message = "Cannot delete details of an inactive memo|لا يمكن حذف تفاصيل مذكرة غير نشطة" });

            if (box.Kind != UOMKinds.Material)
                return Conflict(new { message = "Box is not a material box|الصندوق ليس صندوق مادة" });

            if (await _context.TransferOrderLines.AnyAsync(l => l.UomId == box.Id))
                return Conflict(new { message = "Box is referenced on a transfer order and cannot be removed|الصندوق مُشار إليه في أمر تحويل ولا يمكن إزالته" });

            var initialMoveError = await CheckInitialMoveAsync(box);
            if (initialMoveError is not null)
                return Conflict(new { message = initialMoveError });

            var certOnPo = await _context.CertificatesOfAnalysis
                .Where(c => c.Sample!.UomId == box.Id)
                .Join(_context.PurchaseOrders,
                      c => c.Id,
                      p => p.CertificateOfAnalysisId,
                      (c, p) => c.Id)
                .AnyAsync();
            if (certOnPo)
                return Conflict(new { message = "A certificate from a sample on this box is linked to a purchase order; the box cannot be removed|توجد شهادة من عينة على هذا الصندوق مرتبطة بأمر شراء، لا يمكن إزالة الصندوق" });
            var fcOnPo = await _context.FillingCertificates
                .Where(c => c.Sample.UomId == box.Id)
                 .Join(_context.PurchaseOrders, c => c.Id, p => p.FillingCertificateId, (c, p) => c.Id)
                  .AnyAsync();
            if (fcOnPo)
                return Conflict(new { message = "A filling certificate from a sample on this box is linked to a purchase order; the box cannot be removed|توجد شهادة تعبئة من عينة على هذا الصندوق مرتبطة بأمر شراء، لا يمكن إزالة الصندوق" });
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var samples = await _context.Samples.Where(s => s.UomId == box.Id).ToListAsync();
                var certs = await _context.CertificatesOfAnalysis
                    .Where(c => samples.Select(s => s.Id).Contains(c.SampleId))
                    .ToListAsync();
                var fcs = await _context.FillingCertificates
                    .Where(c => samples.Select(s => s.Id).Contains(c.SampleId))
                    .ToListAsync();
                _context.CertificatesOfAnalysis.RemoveRange(certs);
                _context.FillingCertificates.RemoveRange(fcs);
                _context.Samples.RemoveRange(samples);

                var moves = await _context.StockMoves.Where(m => m.UomId == box.Id).ToListAsync();
                _context.StockMoves.RemoveRange(moves);

                _context.MemoRWDetails.Remove(detail);
                _context.UOMs.Remove(box);

                await _context.SaveChangesAsync();
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.BoxNeedsPutAway, box.Id);

                // Close Action tasks belonging to the samples and certificates deleted with this detail.
                var deletedSampleIds = samples.Select(s => s.Id).ToList();
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.DeliverySample, deletedSampleIds);
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.SamplePendingCertificate, deletedSampleIds);
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.CertificatePendingResult, certs.Select(c => c.Id));
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.CertificateRejected, certs.Select(c => c.Id));
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.FillingCertificatePendingResult, fcs.Select(c => c.Id));
                await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.FillingCertificateRejected, fcs.Select(c => c.Id));

                // D2/D3: Re-evaluate affected CRs in case supplier samples or certs were removed.
                var affectedCrIds = samples
                    .Where(s => s.SampleType == SampleTypes.Supplier && s.ContractReviewId.HasValue)
                    .Select(s => s.ContractReviewId!.Value)
                    .Distinct()
                    .ToList();
                foreach (var crId in affectedCrIds)
                {
                    await _notifications.NotifySupplierSampleNeededAsync(crId);
                    await _notifications.NotifyPurchaseOrderReadyAsync(crId);
                }
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _auditLogService.LogAsync(
                    User, "DeleteMemoRWDetail",
                    $"Deleted detail from memo '{detail.Memo.Number}' (DetailId: {detail.Id}, Barcode: {box.Barcode}, deleted {samples.Count} sample(s), {certs.Count} certificate(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { message = "Detail deleted successfully|تم حذف التفصيل بنجاح" });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        [HttpGet("next-barcode")]
        public async Task<IActionResult> NextBarcode([FromQuery] UOMKinds kind = UOMKinds.Material)
        {
            if (kind != UOMKinds.Material)
                return BadRequest(new { message = "Only Material is supported for now|المواد فقط مدعومة حالياً" });

            var currentMax = await _context.UOMs
                .Where(u => u.Kind == UOMKinds.Material)
                .Select(u => (long?)u.Number)
                .MaxAsync() ?? 0L;

            return Ok(new NextBarcodeResponseDto { CurrentMaxBarcode = currentMax });
        }
        // GET /api/memorwins/{id}/available-shelves?unoccupiedOnly=false
        // Resolves the material through the memo's PO -> CR -> RFQ chain, then the material's
        // type -> flow -> first FlowStep -> that location's shelves.
        [HttpGet("{id}/available-shelves")]
        public async Task<IActionResult> AvailableShelves(int id, [FromQuery] bool unoccupiedOnly = false)
        {
            var memo = await _context.MemoRWIns
                .Include(m => m.PurchaseOrder).ThenInclude(p => p.ContractReview).ThenInclude(c => c.RFQ)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (memo is null) return NotFound(new { message = "Memo not found|المذكرة غير موجود" });

            var rfq = memo.PurchaseOrder.ContractReview.RFQ;
            if (rfq is null)
                return BadRequest(new { message = "Purchase order has no linked contract review / RFQ chain|أمر الشراء لا يحتوي على سلسلة مراجعة عقد / طلب عرض سعر مرتبطة" });

            var material = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == rfq.MaterialId);
            if (material is null)
                return BadRequest(new { message = "Material from RFQ does not exist|المادة من طلب عرض السعر غير موجودة" });

            var isFilling = material.MaterialType.NameEn
                     .Contains("filling", StringComparison.OrdinalIgnoreCase)
                  || material.MaterialType.NameAr
                     .Contains("تعبئة", StringComparison.Ordinal);

            int destinationLocationId;
            if (isFilling)
            {
                destinationLocationId = LocationIds.FillingQuarantine;
            }
            else
            {
                if (material.MaterialType.FlowId is null)
                    return BadRequest(new { message = "Material type has no flow configured|نوع المادة ليس لديه مسار مُعد" });

                var firstStep = await _context.FlowSteps
                    .Where(s => s.FlowId == material.MaterialType.FlowId.Value)
                    .OrderBy(s => s.OrderIndex)
                    .FirstOrDefaultAsync();
                if (firstStep is null)
                    return BadRequest(new { message = "Material type's flow has no steps|مسار نوع المادة لا يحتوي على خطوات" });

                destinationLocationId = firstStep.LocationId;
            }

            var query = _context.Shelves
                .Include(s => s.Location).ThenInclude(l => l.Inventory)
                .Where(s => s.LocationId == destinationLocationId && s.IsActive);

            if (unoccupiedOnly)
                query = query.Where(s => !_context.UOMs.Any(u => u.ShelfId == s.Id));

            var shelves = await query.OrderBy(s => s.Number).ToListAsync();

            var occupiedIds = await _context.UOMs
                .Where(u => u.ShelfId != null && shelves.Select(s => s.Id).Contains(u.ShelfId!.Value))
                .Select(u => u.ShelfId!.Value)
                .Distinct()
                .ToListAsync();

            var occupiedSet = occupiedIds.ToHashSet();

            return Ok(shelves.Select(s => new neotonic.DTOs.Responses.ShelfResponseDto
            {
                Id = s.Id,
                LocationId = s.LocationId,
                LocationCode = s.Location.Code,
                InventoryCode = s.Location.Inventory?.Code,
                Zone = s.Location.Zone,
                Number = s.Number,
                Label = ShelvesController.ShelfLabel(s.Location, s.Number),
                IsActive = s.IsActive,
                IsOccupied = occupiedSet.Contains(s.Id)
            }).ToList());
        }

        // ============================================================
        // Helpers
        // ============================================================

        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";

        private async Task<string?> CheckEditableAsync(UOM box)
        {
            if (await _context.TransferOrderLines.AnyAsync(l => l.UomId == box.Id))
                return "Box is referenced on a transfer order and can no longer be edited";

            return await CheckInitialMoveAsync(box);
        }

        private async Task<string?> CheckInitialMoveAsync(UOM box)
        {
            var moves = await _context.StockMoves.Where(m => m.UomId == box.Id).ToListAsync();
            if (moves.Count != 1)
                return "Box has already moved; it can no longer be edited or removed";

            var m = moves[0];
            if (m.MoveType != StockMoveTypes.Move || m.SourceType != StockMoveSources.None
                || m.FromLocationId != LocationIds.SupplierReturns || m.ToLocationId != box.LocationId)
                return "Box has already moved; it can no longer be edited or removed";

            return null;
        }

        private async Task<MemoRWInResponseDto> ToResponseDto(int id)
        {
            var memo = await _context.MemoRWIns
                .Include(m => m.PurchaseOrder)
                    .ThenInclude(p => p.ContractReview)
                        .ThenInclude(c => c.Supplier)
                .Include(m => m.PurchaseOrder)
                    .ThenInclude(p => p.ContractReview)
                        .ThenInclude(c => c.RFQ)
                            .ThenInclude(r => r.Material)
                .Include(m => m.Worker)
                .Include(m => m.Details)
                    .ThenInclude(d => d.Uom)
                        .ThenInclude(u => u.Material)
                .Include(m => m.Details)
                    .ThenInclude(d => d.Uom)
                        .ThenInclude(u => u.Samples)
                .Include(m => m.Details)
                    .ThenInclude(d => d.Uom)
                        .ThenInclude(u => u.Shelf)
                            .ThenInclude(s => s!.Location)
                                .ThenInclude(l => l.Inventory)
                .FirstAsync(m => m.Id == id);

            var supplier = memo.PurchaseOrder?.ContractReview?.Supplier;
            var review = memo.PurchaseOrder?.ContractReview;
            var material = review?.RFQ?.Material;

            return new MemoRWInResponseDto
            {
                Id = memo.Id,
                Number = memo.Number,
                MemoDate = memo.MemoDate,
                PurchaseOrderId = memo.PurchaseOrderId,
                PurchaseOrderNumber = memo.PurchaseOrder.Number,

                MaterialId = material?.Id,
                MaterialNumber = material?.MaterialNumber,
                MaterialNameEn = material?.NameEn,
                MaterialNameAr = material?.NameAr,

                SupplierId = supplier?.Id,
                SupplierNumber = supplier?.SupplierNumber,
                SupplierNameEn = supplier?.NameEn,
                SupplierNameAr = supplier?.NameAr,

                WorkerId = memo.WorkerId,
                WorkerNumber = memo.Worker.WorkerNumber,
                WorkerNameEn = memo.Worker.NameEn,
                WorkerNameAr = memo.Worker.NameAr,
                Notes = memo.Notes,
                IsActive = memo.IsActive,
                Details = memo.Details
                    .OrderBy(d => d.Uom.Barcode)
                    .Select(d => new MemoRWDetailResponseDto
                    {
                        Id = d.Id,
                        MemoId = d.MemoId,
                        UomId = d.UomId,
                        UomBarcode = d.Uom.Barcode,
                        MaterialId = d.Uom.MaterialId!.Value,
                        MaterialNumber = d.Uom.Material!.MaterialNumber,
                        MaterialNameEn = d.Uom.Material.NameEn,
                        MaterialNameAr = d.Uom.Material.NameAr,
                        Quantity = d.Uom.Quantity,
                        Tear = d.Tear,
                        BWeight = d.Uom.Quantity + d.Tear,
                        ShelfId = d.Uom.ShelfId,
                        ShelfLabel = ShelfLabel(d.Uom.Shelf),
                        Samples = d.Uom.Samples
                            .Where(s => s.IsActive && s.SampleType == SampleTypes.Delivery)
                            .OrderByDescending(s => s.SampleDate).ThenByDescending(s => s.Id)
                            .Select(s => new SampleResponseDto
                            {
                                Id = s.Id,
                                Number = s.Number,
                                SampleType = s.SampleType,
                                SampleDate = s.SampleDate,
                                SupplierId = supplier?.Id,
                                SupplierNumber = supplier?.SupplierNumber,
                                SupplierNameEn = supplier?.NameEn,
                                SupplierNameAr = supplier?.NameAr,
                                ContractReviewId = review?.Id,
                                ContractReviewNumber = review?.Number,
                                MaterialId = d.Uom.MaterialId!.Value,
                                MaterialNumber = d.Uom.Material!.MaterialNumber,
                                MaterialNameEn = d.Uom.Material.NameEn,
                                MaterialNameAr = d.Uom.Material.NameAr,
                                UomId = s.UomId,
                                UomBarcode = d.Uom.Barcode,
                                Notes = s.Notes,
                                IsActive = s.IsActive
                            }).ToList()
                    }).ToList()
            };
        }
        private async Task<MemoRWDetailResponseDto> ToDetailDto(int detailId)
        {
            var d = await _context.MemoRWDetails
                .Include(x => x.Uom).ThenInclude(u => u.Material)
                .Include(x => x.Uom).ThenInclude(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .FirstAsync(x => x.Id == detailId);
            return ToDetailDtoStatic(d);
        }

        private static MemoRWDetailResponseDto ToDetailDtoStatic(MemoRWDetail d)
        {
            var box = d.Uom;
            return new MemoRWDetailResponseDto
            {
                Id = d.Id,
                MemoId = d.MemoId,
                UomId = box.Id,
                UomBarcode = box.Barcode,
                MaterialId = box.MaterialId!.Value,
                MaterialNumber = box.Material!.MaterialNumber,
                MaterialNameEn = box.Material.NameEn,
                MaterialNameAr = box.Material.NameAr,
                Quantity = box.Quantity,
                Tear = d.Tear,
                BWeight = box.Quantity + d.Tear,
                ShelfId = box.ShelfId,
                ShelfLabel = ShelfLabel(box.Shelf)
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