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
    [Route("api/purchaseorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class PurchaseOrdersController : ControllerBase
    {
        private const string DateMessage = "Delivery date must be after the creation date|يجب أن يكون تاريخ التسليم بعد تاريخ الإنشاء";

        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        private readonly INotificationService _notifications;

        public PurchaseOrdersController(AppDbContext context, IAuditLogService auditLogService, INotificationService notifications)
        {
            _context = context;
            _auditLogService = auditLogService;
            _notifications = notifications;
        }

        [Authorize(Roles = "Admin, Manager, Sales")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreatePurchaseOrderDto dto)
        {
            // Load the contract review + material type so we can decide if a certificate is required.
            var review = await _context.ContractReviews
                .Include(c => c.RFQ).ThenInclude(r => r.Material).ThenInclude(m => m.MaterialType)
                .FirstOrDefaultAsync(c => c.Id == dto.ContractReviewId);
            if (review is null || !review.IsActive)
                return BadRequest(new { message = "Contract review does not exist or is inactive|مراجعة العقد غير موجود أو غير نشط" });

            var isFilling = review.RFQ.Material.MaterialType.NameEn
                               .Contains("filling", StringComparison.OrdinalIgnoreCase)
                            || review.RFQ.Material.MaterialType.NameAr
                               .Contains("تعبئة", StringComparison.Ordinal);

            if (isFilling)
            {
                if (!dto.FillingCertificateId.HasValue)
                    return BadRequest(new { message = "Filling certificate is required for filling materials|شهادة التعبئة مطلوبة لمواد التعبئة" });
                if (dto.CertificateOfAnalysisId.HasValue)
                    return BadRequest(new { message = "Certificate of analysis is not applicable for filling materials|شهادة التحليل لا تنطبق على مواد التعبئة" });

                var fc = await _context.FillingCertificates
                    .Include(c => c.Sample)
                    .FirstOrDefaultAsync(c => c.Id == dto.FillingCertificateId.Value);
                if (fc is null || !fc.IsActive)
                    return BadRequest(new { message = "Filling certificate does not exist or is inactive|شهادة التعبئة غير موجود أو غير نشط" });
                if (fc.Sample.ContractReviewId != dto.ContractReviewId)
                    return BadRequest(new { message = "Filling certificate's sample does not belong to this contract review|عينة شهادة التعبئة لا تنتمي إلى مراجعة العقد هذه" });
            }
            else
            {
                if (!dto.CertificateOfAnalysisId.HasValue)
                    return BadRequest(new { message = "Certificate of analysis is required for non-filling materials|شهادة التحليل مطلوبة للمواد غير مواد التعبئة" });
                if (dto.FillingCertificateId.HasValue)
                    return BadRequest(new { message = "Filling certificate is only valid for filling materials|شهادة التعبئة صالحة فقط لمواد التعبئة" });
                var linkError = await ValidateLinksAsync(dto.ContractReviewId, dto.CertificateOfAnalysisId.Value);
                if (linkError is not null) return BadRequest(new { message = linkError });
            }

            var creationDate = dto.CreationDate ?? DateTime.UtcNow;
            var deliveryDate = dto.DeliveryDate!.Value;
            if (deliveryDate.Date <= creationDate.Date)
                return BadRequest(new { message = DateMessage });

            var fulfillmentError = await CheckFulfillmentAsync(dto.ContractReviewId, dto.Quantity!.Value);
            if (fulfillmentError is not null) return BadRequest(new { message = fulfillmentError });

            var order = new PurchaseOrder
            {
                Number = dto.Number.Trim(),
                CreationDate = creationDate,
                ContractReviewId = dto.ContractReviewId,
                CertificateOfAnalysisId = dto.CertificateOfAnalysisId,   // null for filling
                FillingCertificateId = dto.FillingCertificateId,
                Quantity = dto.Quantity.Value,
                DeliveryDate = deliveryDate,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            };

            try
            {
                _context.PurchaseOrders.Add(order);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A purchase order with this number already exists|أمر شراء بهذا الرقم موجود بالفعل" });
            }

            // D4: New PO is Pending -> Admin + Manager Action task to review/approve (no Accounting).
            await _notifications.NotifyRolesAsync(
                new[] { "Admin", "Manager" },
                $"Purchase order {order.Number} created (Pending); review and approve it|تم إنشاء أمر الشراء {order.Number} (معلق)؛ يرجى مراجعته واعتماده",
                NotificationRelatedTypes.PurchaseOrderCreated,
                relatedId: order.Id,
                type: NotificationKinds.Action);

            // D3: Creating a PO completes the 'purchase order can now be created' task for this CR.
            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.PurchaseOrderReadyToCreate, order.ContractReviewId);

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User,
                "CreatePurchaseOrder",
                $"Created purchase order '{order.Number}' (Id: {order.Id}, Contract review: {order.ContractReviewId}, Quantity: {order.Quantity})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }
        [Authorize(Roles = "Admin, Manager, Sales")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdatePurchaseOrderDto dto)
        {
            var order = await _context.PurchaseOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Purchase order not found|أمر الشراء غير موجود" });

            var oldStatus = order.Status;
            var oldContractReviewId = order.ContractReviewId;

            if (!string.IsNullOrWhiteSpace(dto.Number)) order.Number = dto.Number.Trim();
            if (dto.CreationDate.HasValue) order.CreationDate = dto.CreationDate.Value;
            if (dto.DeliveryDate.HasValue) order.DeliveryDate = dto.DeliveryDate.Value;
            if (dto.ContractReviewId.HasValue) order.ContractReviewId = dto.ContractReviewId.Value;
            if (dto.CertificateOfAnalysisId.HasValue) order.CertificateOfAnalysisId = dto.CertificateOfAnalysisId.Value;
            if (dto.Quantity.HasValue) order.Quantity = dto.Quantity.Value;
            if (dto.Status.HasValue) order.Status = dto.Status.Value;
            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (order.DeliveryDate.Date <= order.CreationDate.Date)
                return BadRequest(new { message = DateMessage });

            // Filling vs non-filling rules
            var review = await _context.ContractReviews
                .Include(c => c.RFQ).ThenInclude(r => r.Material).ThenInclude(m => m.MaterialType)
                .FirstOrDefaultAsync(c => c.Id == order.ContractReviewId);
            if (review is null || !review.IsActive)
                return BadRequest(new { message = "Contract review does not exist or is inactive|مراجعة العقد غير موجود أو غير نشط" });

            var isFilling = review.RFQ.Material.MaterialType.NameEn
                               .Contains("filling", StringComparison.OrdinalIgnoreCase)
                            || review.RFQ.Material.MaterialType.NameAr
                               .Contains("تعبئة", StringComparison.Ordinal);



            // reload review + material type (same as existing code) → isFilling
            // then validate:
            if (isFilling)
            {
                if (order.CertificateOfAnalysisId.HasValue)
                    return BadRequest(new { message = "Certificate of analysis is not applicable for filling materials|شهادة التحليل لا تنطبق على مواد التعبئة" });
                if (!order.FillingCertificateId.HasValue)
                    return BadRequest(new { message = "Filling certificate is required for filling materials|شهادة التعبئة مطلوبة لمواد التعبئة" });
                var fc = await _context.FillingCertificates.Include(c => c.Sample)
                    .FirstOrDefaultAsync(c => c.Id == order.FillingCertificateId.Value);
                if (fc is null || !fc.IsActive)
                    return BadRequest(new { message = "Filling certificate does not exist or is inactive|شهادة التعبئة غير موجود أو غير نشط" });
                if (fc.Sample.ContractReviewId != order.ContractReviewId)
                    return BadRequest(new { message = "Filling certificate's sample does not belong to this contract review|عينة شهادة التعبئة لا تنتمي إلى مراجعة العقد هذه" });
            }
            else
            {
                if (order.FillingCertificateId.HasValue)
                    return BadRequest(new { message = "Filling certificate is only valid for filling materials|شهادة التعبئة صالحة فقط لمواد التعبئة" });
                if (!order.CertificateOfAnalysisId.HasValue)
                    return BadRequest(new { message = "Certificate of analysis is required for non-filling materials|شهادة التحليل مطلوبة للمواد غير مواد التعبئة" });
                if (dto.ContractReviewId.HasValue || dto.CertificateOfAnalysisId.HasValue)
                {
                    var linkError = await ValidateLinksAsync(order.ContractReviewId, order.CertificateOfAnalysisId.Value);
                    if (linkError is not null) return BadRequest(new { message = linkError });
                }
            }
            // Re-validate links only when something relevant changed AND a cert is set
            if ((dto.ContractReviewId.HasValue || dto.CertificateOfAnalysisId.HasValue)
                && order.CertificateOfAnalysisId.HasValue)
            {
                var linkError = await ValidateLinksAsync(order.ContractReviewId, order.CertificateOfAnalysisId.Value);
                if (linkError is not null) return BadRequest(new { message = linkError });
            }

            var countsTowardReview = order.Status != POStatus.Cancelled;
            var comingBackFromCancelled = oldStatus == POStatus.Cancelled && countsTowardReview;

            if (countsTowardReview &&
                (dto.Quantity.HasValue || dto.ContractReviewId.HasValue || comingBackFromCancelled))
            {
                var fulfillmentError = await CheckFulfillmentAsync(order.ContractReviewId, order.Quantity, order.Id);
                if (fulfillmentError is not null) return BadRequest(new { message = fulfillmentError });
            }

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A purchase order with this number already exists|أمر شراء بهذا الرقم موجود بالفعل" });
            }

            // D4: Pending approval task closes once PO leaves Pending (Approved or Cancelled).
            if (order.Status != POStatus.Pending)
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderCreated, order.Id);

            // D5: FYI to warehouse on transition to Approved (delivery expected).
            if (oldStatus != order.Status && order.Status == POStatus.Approved)
            {
                var supplierNames = await _context.Suppliers
                    .Where(s => s.Id == review.SupplierId)
                    .Select(s => new { s.NameEn, s.NameAr })
                    .FirstOrDefaultAsync();
                var supplierNameEn = supplierNames != null ? supplierNames.NameEn : string.Empty;
                var supplierNameAr = supplierNames != null ? supplierNames.NameAr : string.Empty;

                await _notifications.NotifyRolesAsync(
                    new[] { "Warehouse", "Warehouse Keeper" },
                    $"Purchase order {order.Number} approved — incoming delivery expected from {supplierNameEn}|تم اعتماد أمر الشراء {order.Number} — من المتوقع وصول شحنة قادمة من {supplierNameAr}",
                    NotificationRelatedTypes.PurchaseOrderApproved,
                    relatedId: order.Id,
                    type: NotificationKinds.Info);
            }

            // D3: Keep 'PO ready to create' in sync when PO status (e.g. Cancelled) or CR changes.
            if (oldStatus != order.Status || oldContractReviewId != order.ContractReviewId)
            {
                await _notifications.NotifyPurchaseOrderReadyAsync(order.ContractReviewId);
                if (oldContractReviewId != order.ContractReviewId)
                    await _notifications.NotifyPurchaseOrderReadyAsync(oldContractReviewId);
            }

            await _context.SaveChangesAsync();

            var statusNote = oldStatus != order.Status
                ? $", Status changed from {oldStatus} to {order.Status}"
                : string.Empty;

            await _auditLogService.LogAsync(
                User,
                "UpdatePurchaseOrder",
                $"Updated purchase order (Id: {order.Id}, Number: {order.Number}){statusNote}",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? contractReviewId = null,
            [FromQuery] POStatus? status=null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = QueryWithIncludes();
            if (contractReviewId.HasValue)
                query = query.Where(p => p.ContractReviewId == contractReviewId.Value);
            if (status.HasValue)
                query = query.Where(p => p.Status == status.Value);
            var ordered = query.OrderByDescending(p => p.CreationDate).ThenByDescending(p => p.Id);
            var totalCount = await ordered.CountAsync();
            var orders = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            var fulfilled = await _context.GetFulfilledQuantitiesAsync(orders.Select(o => o.ContractReviewId));

            return Ok(new PagedResultDto<PurchaseOrderResponseDto>
            {
                Items = orders.Select(o => ToDto(o, fulfilled.GetValueOrDefault(o.ContractReviewId))).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var po = await _context.PurchaseOrders.FindAsync(id);
            if (po is null) return NotFound(new { message = "Purchase Order not found|أمر الشراء غير موجود" });
            return Ok(await ToResponseDto(id));
        }
        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.PurchaseOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Purchase order not found|أمر الشراء غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            if (!dto.IsActive)
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderCreated, order.Id);
            await _notifications.NotifyPurchaseOrderReadyAsync(order.ContractReviewId);
            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User,
                dto.IsActive ? "ActivatePurchaseOrder" : "DeactivatePurchaseOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} purchase order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Purchase order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر الشراء {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.PurchaseOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Purchase order not found|أمر الشراء غير موجود" });

            _context.PurchaseOrders.Remove(order);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(order);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.PurchaseOrderCreated, order.Id);
            await _notifications.NotifyPurchaseOrderReadyAsync(order.ContractReviewId);
            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User,
                "DeletePurchaseOrder",
                $"Deleted purchase order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Purchase order deleted successfully|تم حذف أمر الشراء بنجاح" });
        }

        private async Task<string?> ValidateLinksAsync(int contractReviewId, int? certificateId)
        {
            if (!certificateId.HasValue) return null;
            var review = await _context.ContractReviews.FindAsync(contractReviewId);
            if (review is null || !review.IsActive)
                return "Contract review does not exist or is inactive";

            var certificate = await _context.CertificatesOfAnalysis
                .Include(c => c.Sample)
                .FirstOrDefaultAsync(c => c.Id == certificateId);

            if (certificate is null || !certificate.IsActive)
                return "Certificate of analysis does not exist or is inactive";

            if (certificate.Sample.ContractReviewId != review.Id)
                return "The certificate does not belong to the selected contract review";

            // ---- PM DECISION PENDING (2): only allow accepted certificates ----
            // if (certificate.Result != AnalysisResults.Accepted)
            //     return "A purchase order can only be created from an accepted certificate";

            return null;
        }

        // ---- PM DECISION PENDING (1): over-fulfilment of the contract review ----
        private async Task<string?> CheckFulfillmentAsync(int contractReviewId, decimal quantity, int? excludePurchaseOrderId = null)
        {
            await Task.CompletedTask;
            // var review = await _context.ContractReviews.FindAsync(contractReviewId);
            // var fulfilled = (await _context.GetFulfilledQuantitiesAsync(new[] { contractReviewId }, excludePurchaseOrderId))
            //     .GetValueOrDefault(contractReviewId);
            // if (fulfilled >= review!.Quantity) return "This contract review is already fully covered by purchase orders";
            // if (fulfilled + quantity > review.Quantity)
            //     return $"Quantity exceeds the remaining {review.Quantity - fulfilled} of the contract review";
            return null;
        }

        private IQueryable<PurchaseOrder> QueryWithIncludes() =>
            _context.PurchaseOrders
                .Include(p => p.CertificateOfAnalysis).ThenInclude(c => c.Sample)
                .Include(p => p.ContractReview).ThenInclude(r => r.Supplier)
                .Include(p => p.FillingCertificate)
                .Include(p => p.ContractReview).ThenInclude(r => r.RFQ).ThenInclude(rfq => rfq.Material);

        private async Task<PurchaseOrderResponseDto> ToResponseDto(int id)
        {
            var order = await QueryWithIncludes().FirstAsync(p => p.Id == id);
            var fulfilled = await _context.GetFulfilledQuantitiesAsync(new[] { order.ContractReviewId });
            return ToDto(order, fulfilled.GetValueOrDefault(order.ContractReviewId));
        }

        private static PurchaseOrderResponseDto ToDto(PurchaseOrder p, decimal fulfilled)
        {
            var review = p.ContractReview;
            var rfq = review.RFQ;
            var m = rfq.Material;
            var cert = p.CertificateOfAnalysis;
            var (statusAr, statusEn) = p.Status.GetBilingualNames();

            return new PurchaseOrderResponseDto
            {
                Id = p.Id,
                Number = p.Number,
                CreationDate = p.CreationDate,
                DeliveryDate = p.DeliveryDate,
                Quantity = p.Quantity,

                Status = p.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,

                CertificateOfAnalysisId = p.CertificateOfAnalysisId,
                CertificateNumber = cert?.Number ?? string.Empty,
                CertificateAnalysisDate = cert?.AnalysisDate,
                CertificateResult = cert?.Result,
                CertificateResultNameEn = cert is not null ? cert.Result.GetBilingualNames().En : null,
                CertificateResultNameAr = cert is not null ? cert.Result.GetBilingualNames().Ar : null,


                FillingCertificateId = p.FillingCertificateId,
                FillingCertificateNumber = p.FillingCertificate != null ? p.FillingCertificate.Number.ToString() : null,
                FillingCertificateMatchSpecifications = p.FillingCertificate != null ? p.FillingCertificate.MatchSpecifications : null,

                ContractReviewId = review.Id,
                ContractReviewNumber = review.Number,
                ContractReviewQuantity = review.Quantity,
                ContractReviewFulfilledQuantity = fulfilled,
                ContractReviewRemainingQuantity = Math.Max(0, review.Quantity - fulfilled),
                ContractReviewFulfillmentPercentage = ContractReviewFulfillment.Percentage(fulfilled, review.Quantity),
                ContractReviewIsFulfilled = fulfilled >= review.Quantity,

                SupplierId = review.SupplierId,
                SupplierNumber = review.Supplier.SupplierNumber,
                SupplierNameEn = review.Supplier.NameEn,
                SupplierNameAr = review.Supplier.NameAr,

                MaterialId = m.Id,
                MaterialNumber = m.MaterialNumber,
                MaterialNameEn = m.NameEn,
                MaterialNameAr = m.NameAr,

                Notes = p.Notes,
                IsActive = p.IsActive
            };
        }
    }
}