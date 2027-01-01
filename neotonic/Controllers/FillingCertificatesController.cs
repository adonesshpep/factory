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
    [Route("api/fillingcertificates")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class FillingCertificatesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public FillingCertificatesController(AppDbContext context, IAuditLogService audit, INotificationService notifications)
        {
            _context = context; _audit = audit; _notifications = notifications;
        }

        private string CurrentUserId() =>
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";

        // ---- Create ----
        [Authorize(Roles = "Admin, Lab, QA, Quality Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateFillingCertificateDto dto)
        {
            var sample = await _context.Samples
                .Include(s => s.Uom).ThenInclude(u => u!.Material).ThenInclude(m => m!.MaterialType)
                .Include(s => s.ContractReview).ThenInclude(cr => cr!.RFQ).ThenInclude(r => r.Material).ThenInclude(m => m.MaterialType)
                .FirstOrDefaultAsync(s => s.Id == dto.SampleId);
            if (sample is null || !sample.IsActive)
                return BadRequest(new { message = "Sample does not exist or is inactive|العينة غير موجود أو غير نشط" });

            if (sample.SampleType != SampleTypes.Supplier && sample.SampleType != SampleTypes.Delivery)
                return BadRequest(new { message = "Filling certificate only supports supplier and delivery samples|شهادة التعبئة تدعم فقط عينات المورد وعينات التسليم" });

            // Must be a filling-material sample
            var materialType = sample.SampleType == SampleTypes.Supplier
                ? sample.ContractReview?.RFQ?.Material?.MaterialType
                : sample.Uom?.Material?.MaterialType;
            if (materialType is null || !(materialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                                          || materialType.NameAr.Contains("تعبئة", StringComparison.Ordinal)))
                return BadRequest(new { message = "Filling certificate can only be created for filling-material samples|لا يمكن إنشاء شهادة تعبئة إلا لعينات مواد التعبئة" });

            var cert = new FillingCertificate
            {
                SampleId = sample.Id,
                MatchSpecifications = null,   // pending
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                UserId = CurrentUserId(),
                CreatedAt = DateTime.UtcNow
            };
            if (dto.Number.HasValue) cert.Number = dto.Number.Value;

            try { _context.FillingCertificates.Add(cert); await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            { return Conflict(new { message = "A filling certificate with this number already exists|شهادة تعبئة بهذا الرقم موجودة بالفعل" }); }

            await _notifications.CloseSampleCertificateTasksAsync(sample.Id);
            await _notifications.NotifyAsync(
                "Admin",
                $"Filling certificate {cert.Number} is pending a result|شهادة التعبئة {cert.Number} بانتظار تحديد النتيجة",
                NotificationRelatedTypes.FillingCertificatePendingResult,
                relatedId: cert.Id,
                type: NotificationKinds.Action);

            // D3: PO creation unblocks once an active filling certificate exists for the CR.
            if (sample.ContractReviewId.HasValue)
                await _notifications.NotifyPurchaseOrderReadyAsync(sample.ContractReviewId.Value);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "CreateFillingCertificate",
                $"Created filling certificate '{cert.Number}' for sample {sample.Number} (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(cert.Id));
        }

        // ---- Update (Notes only) ----
        [Authorize(Roles = "Admin, Lab, QA, Quality Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateFillingCertificateDto dto)
        {
            var cert = await _context.FillingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Filling certificate not found|شهادة التعبئة غير موجود" });

            if (dto.Notes != null)
                cert.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateFillingCertificate",
                $"Updated filling certificate (Id: {cert.Id}, Number: {cert.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(cert.Id));
        }

        // ---- Set Result (Admin) — sets MatchSpecifications, moves delivery box ----
        [Authorize(Roles = "Admin")]
        [HttpPut("result/{id}")]
        public async Task<IActionResult> SetResult(int id, SetFillingCertificateResultDto dto)
        {
            var cert = await _context.FillingCertificates
                .Include(c => c.Sample)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cert is null) return NotFound(new { message = "Filling certificate not found|شهادة التعبئة غير موجود" });

            var match = dto.MatchSpecifications!.Value;

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var sample = cert.Sample;
                bool boxMoved = false;
                int? newLocationId = null;

                if (sample.SampleType == SampleTypes.Delivery)
                {
                    if (sample.UomId is null)
                    {
                        await tx.RollbackAsync();
                        return BadRequest(new { message = "Delivery sample is not linked to a box|عينة التسليم غير مرتبطة بصندوق" });
                    }

                    var box = await _context.UOMs
                        .FromSqlRaw("SELECT * FROM uoms WITH (UPDLOCK) WHERE Id = {0}", sample.UomId.Value)
                        .Include(u => u.Location)
                        .FirstOrDefaultAsync();
                    if (box is null)
                    {
                        await tx.RollbackAsync();
                        return BadRequest(new { message = "Box for this sample no longer exists|الصندوق الخاص بهذه العينة لم يعد موجوداً" });
                    }

                    // Reservation guard
                    var hasDoneReservation = await _context.TransferOrderLines
                        .AnyAsync(l => l.UomId == box.Id && l.TransferOrder.Status == TransferOrderStatuses.Done);
                    if (hasDoneReservation)
                    {
                        await tx.RollbackAsync();
                        return Conflict(new { message = "Box is reserved on a Done transfer order|الصندوق محجوز في أمر تحويل مكتمل" });
                    }

                    // Current zone guard
                    if (box.Location.Kind != LocationKinds.Inventory || box.Location.Zone is null)
                    {
                        await tx.RollbackAsync();
                        return Conflict(new { message = "Box is not in a real inventory zone; cannot apply certificate result|الصندوق ليس في منطقة مخزون فعلية، لا يمكن تطبيق نتيجة الشهادة" });
                    }

                    var invId = box.Location.InventoryId!.Value;
                    var targetZone = match ? InventoryZones.Accepted : InventoryZones.Rejected;
                    var targetLocation = await _context.Locations
                        .FirstOrDefaultAsync(l => l.InventoryId == invId && l.Zone == targetZone);
                    if (targetLocation is null)
                    {
                        await tx.RollbackAsync();
                        return Conflict(new { message = "Target zone is missing from the inventory|منطقة الهدف مفقودة من المخزون" });
                    }

                    if (box.LocationId != targetLocation.Id || box.ShelfId is not null)
                    {
                        var fromLoc = box.Location;
                        var fromShelfId = box.ShelfId;
                        box.LocationId = targetLocation.Id;
                        box.ShelfId = null;

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLoc.Id,
                            ToLocationId = targetLocation.Id,
                            FromShelfId = fromShelfId,
                            ToShelfId = null,
                            Quantity = box.Quantity,
                            MoveType = StockMoveTypes.Move,
                            SourceType = StockMoveSources.FillingCertificate,
                            SourceId = cert.Id,
                            Reason = "Filling certificate result set",
                            MoveDate = DateTime.UtcNow,
                            UserId = CurrentUserId()
                        });

                        boxMoved = true;
                        newLocationId = targetLocation.Id;
                    }

                    // Sibling certificates deactivated (latest active wins)
                    var siblings = await _context.FillingCertificates
                        .Where(c => c.SampleId == sample.Id && c.Id != cert.Id && c.IsActive)
                        .ToListAsync();
                    foreach (var s in siblings) s.IsActive = false;

                    if (boxMoved)
                    {
                        await _notifications.NotifyRolesAsync(
                            new[] { "Warehouse", "Warehouse Keeper" },
                            $"Box {box.Barcode} moved to {targetLocation.NameEn}; put it away|تم نقل الصندوق {box.Barcode} إلى {targetLocation.NameAr}؛ قم بوضعه على الرف",
                            NotificationRelatedTypes.BoxNeedsPutAway,
                            relatedId: box.Id,
                            type: NotificationKinds.Action);
                    }
                }

                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.FillingCertificatePendingResult, cert.Id);

                if (!match)
                {
                    if (sample.UomId.HasValue)
                    {
                        await _notifications.NotifyRolesAsync(
                            new[] { "Admin", "QA", "Quality Manager" },
                            $"Filling certificate {cert.Number} rejected; decide on the box (return / scrap / quarantine)|شهادة التعبئة {cert.Number} مرفوضة؛ حدد الإجراء على الصندوق (إرجاع / إتلاف / حجر)",
                            NotificationRelatedTypes.FillingCertificateRejected,
                            relatedId: cert.Id,
                            type: NotificationKinds.Action);
                    }
                    else
                    {
                        await _notifications.NotifyRolesAsync(
                            new[] { "Admin", "QA", "Quality Manager" },
                            $"Filling certificate {cert.Number} for supplier sample rejected; follow up with supplier|شهادة التعبئة {cert.Number} لعينة المورد مرفوضة؛ تابع مع المورد",
                            NotificationRelatedTypes.FillingCertificateRejected,
                            relatedId: cert.Id,
                            type: NotificationKinds.Info);
                    }
                }
                else
                {
                    await _notifications.MarkRelatedDoneAsync(
                        NotificationRelatedTypes.FillingCertificateRejected, cert.Id);
                }

                cert.MatchSpecifications = match;
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "SetFillingCertificateResult",
                    $"Set MatchSpecifications={match} on filling certificate {cert.Number} (Id: {cert.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(cert.Id));
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ---- Read ----
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
            [FromQuery] int? sampleId = null, [FromQuery] SampleTypes? sampleType = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = QueryWithIncludes();
            if (sampleId.HasValue) query = query.Where(c => c.SampleId == sampleId.Value);
            if (sampleType.HasValue) query = query.Where(c => c.Sample.SampleType == sampleType.Value);

            var ordered = query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id);
            var total = await ordered.CountAsync();
            var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<FillingCertificateResponseDto>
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
            var exists = await _context.FillingCertificates.AnyAsync(c => c.Id == id);
            if (!exists) return NotFound(new { message = "Filling certificate not found|شهادة التعبئة غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        // ---- Status / Delete ----
        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var cert = await _context.FillingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Filling certificate not found|شهادة التعبئة غير موجود" });

            cert.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            var crId = await _context.Samples
                .Where(s => s.Id == cert.SampleId)
                .Select(s => s.ContractReviewId)
                .FirstOrDefaultAsync();
            if (crId.HasValue)
                await _notifications.NotifyPurchaseOrderReadyAsync(crId.Value);
            if (!dto.IsActive)
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.FillingCertificatePendingResult, cert.Id);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateFillingCertificate" : "DeactivateFillingCertificate",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} filling certificate '{cert.Number}' (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Filling certificate {(dto.IsActive ? "activated" : "deactivated")} successfully|شهادة التعبئة {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var cert = await _context.FillingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Filling certificate not found|شهادة التعبئة غير موجود" });

            _context.FillingCertificates.Remove(cert);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException) { return Conflict(await _context.GetDeleteConflictsAsync(cert)); }

            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.FillingCertificatePendingResult, cert.Id);
            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.FillingCertificateRejected, cert.Id);
            await _notifications.NotifySampleNeedsCertificateAsync(cert.SampleId);
            var crId = await _context.Samples
                .Where(s => s.Id == cert.SampleId)
                .Select(s => s.ContractReviewId)
                .FirstOrDefaultAsync();
            if (crId.HasValue)
                await _notifications.NotifyPurchaseOrderReadyAsync(crId.Value);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "DeleteFillingCertificate",
                $"Deleted filling certificate '{cert.Number}' (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Filling certificate deleted successfully|تم حذف شهادة التعبئة بنجاح" });
        }

        // ---- Helpers ----
        private IQueryable<FillingCertificate> QueryWithIncludes() =>
            _context.FillingCertificates
                .Include(c => c.Sample)
                    .ThenInclude(s => s.Uom).ThenInclude(u => u!.Material)
                .Include(c => c.Sample)
                    .ThenInclude(s => s.ContractReview).ThenInclude(cr => cr!.Supplier)
                .Include(c => c.Sample)
                    .ThenInclude(s => s.ContractReview).ThenInclude(cr => cr!.RFQ).ThenInclude(r => r.Material);

        private async Task<FillingCertificateResponseDto> ToResponseDto(int id)
        {
            var cert = await QueryWithIncludes().FirstAsync(c => c.Id == id);
            return ToDto(cert);
        }

        private static FillingCertificateResponseDto ToDto(FillingCertificate c)
        {
            var s = c.Sample;
            var (sampleTypeAr, sampleTypeEn) = s.SampleType.GetBilingualNames();
            Supplier? supplier = null;
            ContractReview? review = null;
            Material? material = null;

            if (s.SampleType == SampleTypes.Supplier)
            {
                review = s.ContractReview!;
                supplier = review.Supplier;
                material = review.RFQ.Material;
            }
            else
            {
                material = s.Uom?.Material;
            }

            return new FillingCertificateResponseDto
            {
                Id = c.Id,
                Number = c.Number,
                SampleId = c.SampleId,
                SampleNumber = s.Number,
                SampleType = s.SampleType,
                SampleTypeNameEn = sampleTypeEn,
                SampleTypeNameAr = sampleTypeAr,
                MatchSpecifications = c.MatchSpecifications,

                SupplierId = supplier?.Id,
                SupplierNumber = supplier?.SupplierNumber,
                SupplierNameEn = supplier?.NameEn,
                SupplierNameAr = supplier?.NameAr,

                ContractReviewId = review?.Id,
                ContractReviewNumber = review?.Number,

                MaterialId = material?.Id,
                MaterialNumber = material?.MaterialNumber,
                MaterialNameEn = material?.NameEn,
                MaterialNameAr = material?.NameAr,

                UomId = s.UomId,
                UomBarcode = s.Uom?.Barcode,

                Notes = c.Notes,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                UserId = c.UserId
            };
        }
    }
}