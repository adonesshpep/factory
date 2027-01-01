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
using Microsoft.AspNetCore.Mvc.ModelBinding;
using neotonic.Services;

namespace neotonic.Controllers
{
    [Route("api/fillingorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class FillingOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly ITransferOrderService _transfer;
        private readonly INotificationService _notifications;

        public FillingOrdersController(AppDbContext context, IAuditLogService audit, ITransferOrderService transfer, INotificationService notifications)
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
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateFillingOrderDto dto)
        {
            var sellable = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == dto.SellableProductId && p.IsActive);
            if (sellable is null)
                return BadRequest(new { message = "Sellable product does not exist or is inactive|Sellable product غير موجود أو غير نشط" });
            if (sellable.Kind != ProductKinds.Sellable)
                return BadRequest(new { message = "Selected product is not of kind Sellable|المنتج المحدد ليس من نوع قابل للبيع" });
            if (sellable.Weight is null || sellable.Weight <= 0)
                return BadRequest(new { message = "Sellable product has no weight configured|المنتج القابل للبيع لا يحتوي على وزن مُعد" });
            if (sellable.SourceProductId is null)
                return BadRequest(new { message = "Sellable product has no source (storage) product|المنتج القابل للبيع لا يحتوي على منتج مصدر (تخزين)" });

            var filling = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.FillingMaterialId && m.IsActive);
            if (filling is null)
                return BadRequest(new { message = "Filling material does not exist or is inactive|مادة التعبئة غير موجود أو غير نشط" });
            if (!filling.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                && !filling.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                return BadRequest(new { message = "Selected material is not of material type 'filling'|المادة المحددة ليست من نوع مادة 'تعبئة'" });

            var departmentName = dto.DepartmentName?.Trim();
            if (string.IsNullOrWhiteSpace(departmentName))
                return BadRequest(new { message = "Department name is required|اسم القسم مطلوب" });

            // ---- Big UOMs ----
            var bigIds = dto.BigUomIds.Distinct().ToList();
            if (bigIds.Count != dto.BigUomIds.Count)
                return BadRequest(new { message = "Duplicate big UOM in selection|وحدة قياس كبيرة مكررة في الاختيار" });

            var bigUoms = await _context.UOMs.Where(u => bigIds.Contains(u.Id)).ToListAsync();
            if (bigUoms.Count != bigIds.Count)
                return BadRequest(new { message = "One or more big UOMs do not exist|وحدة قياس كبيرة واحدة أو أكثر غير موجودة" });

            var badBig = bigUoms.Where(u =>
                u.Kind != UOMKinds.Product
                || u.ProductId != sellable.SourceProductId
                || u.LocationId != LocationIds.ProductsProducedAccepted
                || u.Quantity <= 0).ToList();
            if (badBig.Count > 0)
                return BadRequest(new
                {
                    message = "Some big UOMs are invalid (wrong kind/product/location or zero quantity)|بعض وحدات القياس الكبيرة غير صالحة (نوع/منتج/موقع خاطئ أو كمية صفر)",
                    badUomIds = badBig.Select(b => b.Id).ToList()
                });

            // ---- Filling-material UOMs ----
            var fillIds = dto.FillingMaterialUomIds.Distinct().ToList();
            if (fillIds.Count != dto.FillingMaterialUomIds.Count)
                return BadRequest(new { message = "Duplicate filling-material UOM in selection|وحدة قياس مادة تعبئة مكررة في الاختيار" });

            var fillUoms = await _context.UOMs.Where(u => fillIds.Contains(u.Id)).ToListAsync();
            if (fillUoms.Count != fillIds.Count)
                return BadRequest(new { message = "One or more filling-material UOMs do not exist|وحدة قياس مادة تعبئة واحدة أو أكثر غير موجودة" });

            var badFill = fillUoms.Where(u =>
                u.Kind != UOMKinds.Material
                || u.MaterialId != filling.Id
                || u.LocationId != LocationIds.FillingAccepted
                || u.Quantity <= 0).ToList();
            if (badFill.Count > 0)
                return BadRequest(new
                {
                    message = "Some filling-material UOMs are invalid (wrong kind/material/location or zero quantity)|بعض وحدات قياس مواد التعبئة غير صالحة (نوع/مادة/موقع خاطئ أو كمية صفر)",
                    badUomIds = badFill.Select(b => b.Id).ToList()
                });

            var fillUnitsSum = fillUoms.Sum(u => u.Quantity);
            //there used to be a check here , dude this code is never ending i will leave this comment for the aliens after 1000 year to see what we were dealing with
            // ---- Additional materials ----
            List<int> additional = (dto.AdditionalMaterialIds ?? new List<int>()).Distinct().ToList();
            if (additional.Count > 0)
            {
                var addMaterials = await _context.Materials
                    .Include(m => m.MaterialType)
                    .Where(m => additional.Contains(m.Id) && m.IsActive)
                    .ToListAsync();
                if (addMaterials.Count != additional.Count)
                    return BadRequest(new { message = "One or more additional materials do not exist or are inactive|مادة إضافية واحدة أو أكثر غير موجودة أو غير نشطة" });
                var notFilling = addMaterials.Where(m =>
                    !m.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                    && !m.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal)).ToList();
                if (notFilling.Count > 0)
                    return BadRequest(new { message = "One or more additional materials are not of material type 'filling'|مادة إضافية واحدة أو أكثر ليست من نوع مادة 'تعبئة'" });
            }
            // ---- Packaging materials ----
            var packagingInput = dto.PackagingMaterials ?? new List<PackagingMaterialInputDto>();

            var pkgMatIds = packagingInput.Select(p => p.MaterialId).ToList();
            if (pkgMatIds.Distinct().Count() != pkgMatIds.Count)
                return BadRequest(new { message = "Duplicate packaging material in selection|مادة تعبئة وتغليف مكررة في الاختيار" });

            if (pkgMatIds.Contains(filling.Id))
                return BadRequest(new { message = "Packaging materials cannot include the primary filling material|لا يمكن أن تتضمن مواد التعبئة والتغليف مادة التعبئة الأساسية" });
            if (additional.Any(id => pkgMatIds.Contains(id)))
                return BadRequest(new { message = "Packaging materials cannot overlap with additional filling materials|لا يمكن أن تتداخل مواد التعبئة والتغليف مع مواد التعبئة الإضافية" });

            var pkgMaterials = new List<Material>();
            foreach (var pm in packagingInput)
            {
                var m = await _context.Materials.Include(x => x.MaterialType)
                    .FirstOrDefaultAsync(x => x.Id == pm.MaterialId && x.IsActive);
                if (m is null)
                    return BadRequest(new { message = $"Packaging material {pm.MaterialId} does not exist or is inactive|مادة التعبئة والتغليف {pm.MaterialId} غير موجودة أو غير نشطة" });
                if (!m.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                    && !m.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                    return BadRequest(new { message = $"Packaging material {m.MaterialNumber} is not of material type 'filling'|مادة التعبئة والتغليف {m.MaterialNumber} ليست من نوع مادة 'تعبئة'" });

                var lineUomIds = pm.UomLines.Select(l => l.UomId).ToList();
                if (lineUomIds.Distinct().Count() != lineUomIds.Count)
                    return BadRequest(new { message = $"Duplicate UOM in packaging material {m.MaterialNumber}|وحدة قياس مكررة في مادة التعبئة والتغليف {m.MaterialNumber}" });

                var lineUoms = await _context.UOMs.Where(u => lineUomIds.Contains(u.Id)).ToListAsync();
                if (lineUoms.Count != lineUomIds.Count)
                    return BadRequest(new { message = $"One or more UOMs do not exist for packaging material {m.MaterialNumber}|وحدة قياس واحدة أو أكثر غير موجودة لمادة التعبئة والتغليف {m.MaterialNumber}" });

                foreach (var line in pm.UomLines)
                {
                    var box = lineUoms.First(b => b.Id == line.UomId);
                    if (box.Kind != UOMKinds.Material || box.MaterialId != m.Id)
                        return BadRequest(new { message = $"Box {box.Barcode} is not of packaging material {m.MaterialNumber}|الصندوق {box.Barcode} ليس من مادة التعبئة والتغليف {m.MaterialNumber}" });
                    if (box.LocationId != LocationIds.FillingAccepted)
                        return BadRequest(new { message = $"Box {box.Barcode} is not in Filling Accepted|الصندوق {box.Barcode} ليس في مقبول التعبئة" });
                    if (box.Quantity <= 0)
                        return BadRequest(new { message = $"Box {box.Barcode} has zero quantity|الصندوق {box.Barcode} كميته صفر" });
                    if (line.Quantity > box.Quantity)
                        return BadRequest(new { message = $"Box {box.Barcode} has only {box.Quantity} available|الصندوق {box.Barcode} يحتوي فقط على {box.Quantity} متاح" });
                }
                pkgMaterials.Add(m);
            }
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = new FillingOrder
                {
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    DepartmentName = departmentName,
                    SellableProductId = sellable.Id,
                    FillingMaterialId = filling.Id,
                    FillingMaterialUnits = dto.FillingMaterialUnits,
                    Split = dto.Split,
                    Status = FillingOrderStatuses.New,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    AdditionalMaterials = additional.Select(mid => new FillingOrderAdditionalMaterial
                    {
                        MaterialId = mid
                    }).ToList(),
                    PackagingMaterials = packagingInput.Select(p => new FillingOrderPackagingMaterial
                    {
                        MaterialId = p.MaterialId
                    }).ToList(),
                };
                if (dto.Number.HasValue) order.Number = dto.Number.Value;

                _context.FillingOrders.Add(order);
                await _context.SaveChangesAsync();

                // Product RO (Big UOMs)
                var productTransfer = await _transfer.CreateAsync(
                    LocationIds.ProductsProducedAccepted,
                    LocationIds.VirtualFilling,
                    UOMKinds.Product, null, sellable.SourceProductId,
                    bigUoms.Sum(b => b.Quantity),
                    allowOffFlowDestination: true);
                await _transfer.SetLinesAsync(productTransfer.Id,
                    bigUoms.Select(b => (b.Id, b.Quantity)));

                _context.ReleaseOrders.Add(new ReleaseOrder
                {
                    FillingOrderId = order.Id,
                    TransferOrderId = productTransfer.Id
                });

                // Filling-material RO
                var fillingTransfer = await _transfer.CreateAsync(
                    LocationIds.FillingAccepted,
                    LocationIds.VirtualFilling,
                    UOMKinds.Material, filling.Id, null,
                    fillUnitsSum,
                    allowOffFlowDestination: true);
                await _transfer.SetLinesAsync(fillingTransfer.Id,
                    fillUoms.Select(u => (u.Id, u.Quantity)));

                _context.ReleaseOrders.Add(new ReleaseOrder
                {
                    FillingOrderId = order.Id,
                    TransferOrderId = fillingTransfer.Id
                });
                // Packaging materials — one release order per material
                for (int i = 0; i < packagingInput.Count; i++)
                {
                    var pm = packagingInput[i];
                    var m = pkgMaterials[i];
                    var total = pm.UomLines.Sum(l => l.Quantity);

                    var pkgTransfer = await _transfer.CreateAsync(
                        LocationIds.FillingAccepted,
                        LocationIds.VirtualFilling,
                        UOMKinds.Material, m.Id, null,
                        total,
                        allowOffFlowDestination: true);
                    await _transfer.SetLinesAsync(pkgTransfer.Id,
                        pm.UomLines.Select(l => (l.UomId, l.Quantity)));

                    _context.ReleaseOrders.Add(new ReleaseOrder
                    {
                        FillingOrderId = order.Id,
                        TransferOrderId = pkgTransfer.Id
                    });
                }
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateFillingOrder",
                    $"Created filling order '{order.Number}' for '{sellable.ProductNumber}' (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A filling order with this number already exists|أمر تعبئة بهذا الرقم موجود بالفعل" });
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

        // ============================================================
        // MARK DONE
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.FillingOrders
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.New)
                return Conflict(new { message = "Only New filling orders can be marked as Done|يمكن تعليم أوامر التعبئة الجديدة كمكتملة فقط" });
            if (order.ReleaseOrders.Count == 0)
                return Conflict(new { message = "Filling order has no release orders|أمر التعبئة لا يحتوي على أوامر صرف" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var ro in order.ReleaseOrders)
                {
                    if (ro.TransferOrderId is null)
                        throw new InvalidOperationException($"Release order {ro.Number} has no transfer order|أمر الصرف {ro.Number} لا يحتوي على أمر تحويل");
                    await _transfer.MarkDoneAsync(ro.TransferOrderId.Value);
                }
                order.Status = FillingOrderStatuses.Done;

                foreach (var ro in order.ReleaseOrders)
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Warehouse", "Warehouse Keeper" },
                        $"Filling order {order.Number}: release order {ro.Number} is Done and ready to finish|أمر التعبئة {order.Number}: أمر الصرف {ro.Number} مكتمل وجاهز للإنهاء",
                        NotificationRelatedTypes.ReleaseOrderDone,
                        relatedId: ro.Id,
                        type: NotificationKinds.Action);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "MarkFillingOrderDone",
                    $"Marked filling order '{order.Number}' Done (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (InvalidOperationException ex) { await tx.RollbackAsync(); return BadRequest(new { message = ex.Message }); }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // START
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/start")]
        public async Task<IActionResult> Start(int id)
        {
            var order = await _context.FillingOrders
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.Done)
                return Conflict(new { message = "Only Done filling orders can be started|يمكن بدء أوامر التعبئة المكتملة فقط" });

            var notFinished = order.ReleaseOrders
                .Where(r => r.TransferOrder is null || r.TransferOrder.Status != TransferOrderStatuses.Executed)
                .Select(r => r.Number)
                .ToList();
            if (notFinished.Count > 0)
                return Conflict(new
                {
                    message = $"Cannot start: {notFinished.Count} release order(s) not yet finished|لا يمكن البدء: {notFinished.Count} أمر(أوامر) صرف لم تنتهِ بعد",
                    releaseOrdersNotFinished = notFinished
                });

            order.Status = FillingOrderStatuses.InProgress;
            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.FillingOrderReadyToStart, order.Id);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "StartFillingOrder",
                $"Started filling order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // ============================================================
        // FILL (one pack)
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/fill")]
        public async Task<IActionResult> Fill(int id, FillFillingOrderDto dto)
        {
            var order = await _context.FillingOrders
                .Include(o => o.SellableProduct)
                .Include(o => o.AdditionalMaterials)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.InProgress)
                return Conflict(new { message = "Fill is only available while the order is InProgress|التعبئة متاحة فقط عندما يكون الأمر قيد التنفيذ" });

            var bigUom = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == dto.BigUomId);
            if (bigUom is null) return BadRequest(new { message = "Big UOM not found|وحدة القياس الكبيرة غير موجودة" });
            if (bigUom.Kind != UOMKinds.Product || bigUom.ProductId != order.SellableProduct.SourceProductId)
                return BadRequest(new { message = "UOM is not a big product UOM for this order's source product|وحدة القياس ليست وحدة قياس منتج كبيرة لمنتج المصدر الخاص بهذا الأمر" });
            if (bigUom.LocationId != LocationIds.VirtualFilling)
                return BadRequest(new { message = "Big UOM is not at Virtual Filling|وحدة القياس الكبيرة ليست في موقع التعبئة الافتراضي" });

            var fillUom = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == dto.FillingMaterialUomId);
            if (fillUom is null) return BadRequest(new { message = "Filling-material UOM not found|وحدة قياس مادة التعبئة غير موجودة" });
            if (fillUom.Kind != UOMKinds.Material)
                return BadRequest(new { message = "Filling-material UOM is not a material box|وحدة قياس مادة التعبئة ليست صندوق مادة" });
            if (fillUom.LocationId != LocationIds.VirtualFilling)
                return BadRequest(new { message = "Filling-material UOM is not at Virtual Filling|وحدة قياس مادة التعبئة ليست في موقع التعبئة الافتراضي" });

            var allowedMaterialIds = new HashSet<int> { order.FillingMaterialId };
            foreach (var am in order.AdditionalMaterials) allowedMaterialIds.Add(am.MaterialId);
            if (!fillUom.MaterialId.HasValue || !allowedMaterialIds.Contains(fillUom.MaterialId.Value))
                return BadRequest(new { message = "Filling-material UOM's material is not allowed on this order|مادة وحدة قياس التعبئة غير مسموح بها في هذا الأمر" });

            var weightPerFill = order.Split * order.SellableProduct.Weight!.Value;
            if (bigUom.Quantity < weightPerFill)
                return Conflict(new { message = $"Big UOM has only {bigUom.Quantity}, need {weightPerFill}|وحدة القياس الكبيرة تحتوي فقط على {bigUom.Quantity}، المطلوب {weightPerFill}" });
            if (fillUom.Quantity < order.Split)
                return Conflict(new { message = $"Filling-material UOM has only {fillUom.Quantity}, need {order.Split}|وحدة قياس مادة التعبئة تحتوي فقط على {fillUom.Quantity}، المطلوب {order.Split}" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                bigUom.Quantity -= weightPerFill;
                fillUom.Quantity -= order.Split;

                var fill = new FillingOrderFill
                {
                    FillingOrderId = order.Id,
                    BigUomId = bigUom.Id,
                    FillingMaterialUomId = fillUom.Id,
                    WeightConsumed = weightPerFill,
                    UnitsInPack = order.Split,
                    UserId = CurrentUserId(),
                    CreatedAt = DateTime.UtcNow
                };
                _context.FillingOrderFills.Add(fill);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "FillFillingOrder",
                    $"Filled 1 pack (Split {order.Split}) for filling order '{order.Number}' from big {bigUom.Barcode} + filling {fillUom.Barcode}",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new
                {
                    fillId = fill.Id,
                    bigUomRemaining = bigUom.Quantity,
                    fillingMaterialUomRemaining = fillUom.Quantity
                });
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // GET FILLING (bring in more filling material)
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/get-filling")]
        public async Task<IActionResult> GetFilling(int id, GetFillingDto dto)
        {
            var order = await _context.FillingOrders
          .Include(o => o.AdditionalMaterials)
          .Include(o => o.PackagingMaterials)
          .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.InProgress)
                return Conflict(new { message = "Get-Filling is only available while the order is InProgress|الحصول على التعبئة متاح فقط عندما يكون الأمر قيد التنفيذ" });

            var allowedMaterialIds = new HashSet<int> { order.FillingMaterialId };
            foreach (var am in order.AdditionalMaterials) allowedMaterialIds.Add(am.MaterialId);
            foreach (var pm in order.PackagingMaterials) allowedMaterialIds.Add(pm.MaterialId);
            if (!allowedMaterialIds.Contains(dto.FillingMaterialId))
                return BadRequest(new { message = "This material is not on the order's allowed filling-material list|هذه المادة ليست ضمن قائمة مواد التعبئة المسموح بها للأمر" });

            var material = await _context.Materials.FindAsync(dto.FillingMaterialId);
            if (material is null || !material.IsActive)
                return BadRequest(new { message = "Filling material does not exist or is inactive|مادة التعبئة غير موجود أو غير نشط" });

            var uomIds = dto.Lines.Select(l => l.UomId).ToList();
            if (uomIds.Distinct().Count() != uomIds.Count)
                return BadRequest(new { message = "Duplicate UOM in lines|وحدة قياس مكررة في السطور" });

            foreach (var line in dto.Lines)
            {
                var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == line.UomId);
                if (box is null) return BadRequest(new { message = $"Box {line.UomId} does not exist|الصندوق {line.UomId} غير موجود" });
                if (box.Kind != UOMKinds.Material || box.MaterialId != material.Id)
                    return BadRequest(new { message = $"Box {box.Barcode} is not of the requested material|الصندوق {box.Barcode} ليس من المادة المطلوبة" });
                if (box.LocationId != LocationIds.FillingAccepted)
                    return BadRequest(new { message = $"Box {box.Barcode} is not in Filling Accepted|الصندوق {box.Barcode} ليس في مقبول التعبئة" });
                if (line.Quantity > box.Quantity)
                    return BadRequest(new { message = $"Box {box.Barcode} has only {box.Quantity} available|الصندوق {box.Barcode} يحتوي فقط على {box.Quantity} متاح" });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var transfer = await _transfer.CreateAsync(
                    LocationIds.FillingAccepted,
                    LocationIds.VirtualFilling,
                    UOMKinds.Material, material.Id, null,
                    dto.Lines.Sum(l => l.Quantity),
                    allowOffFlowDestination: true);
                await _transfer.SetLinesAsync(transfer.Id, dto.Lines.Select(l => (l.UomId, l.Quantity)));
                await _transfer.MarkDoneAsync(transfer.Id);

                var release = new ReleaseOrder
                {
                    FillingOrderId = order.Id,
                    TransferOrderId = transfer.Id,
                    Notes = "Additional filling material requested during fill"
                };
                _context.ReleaseOrders.Add(release);
                await _context.SaveChangesAsync();

                await _transfer.FinishAsync(transfer.Id, dto.Lines.Select(l => l.UomId));
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "GetFillingForFillingOrder",
                    $"Brought in more filling material '{material.MaterialNumber}' for FO '{order.Number}' (ReleaseOrder: {release.Number})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { releaseOrderId = release.Id, transferOrderId = transfer.Id });
            }
            catch (InvalidOperationException ex) { await tx.RollbackAsync(); return BadRequest(new { message = ex.Message }); }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // SCRAP FILLING
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/scrap-filling")]
        public async Task<IActionResult> ScrapFilling(int id, ScrapFillingDto dto)
        {
            var order = await _context.FillingOrders
                .Include(o => o.AdditionalMaterials)
                .Include(o => o.PackagingMaterials)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.InProgress)
                return Conflict(new { message = "Scrap is only available while the order is InProgress|الإتلاف متاح فقط عندما يكون الأمر قيد التنفيذ" });

            var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == dto.FillingMaterialUomId);
            if (box is null) return BadRequest(new { message = "Filling-material UOM not found|وحدة قياس مادة التعبئة غير موجودة" });
            if (box.Kind != UOMKinds.Material)
                return BadRequest(new { message = "UOM is not a material box|وحدة القياس ليست صندوق مادة" });
            if (box.LocationId != LocationIds.VirtualFilling)
                return BadRequest(new { message = "UOM is not at Virtual Filling|وحدة القياس ليست في موقع التعبئة الافتراضي" });
            if (dto.Units > box.Quantity)
                return Conflict(new { message = $"UOM has only {box.Quantity} units|وحدة القياس تحتوي فقط على {box.Quantity} وحدة" });

            var allowedMaterialIds = new HashSet<int> { order.FillingMaterialId };
            foreach (var am in order.AdditionalMaterials) allowedMaterialIds.Add(am.MaterialId);
            foreach (var pm in order.PackagingMaterials) allowedMaterialIds.Add(pm.MaterialId);
            if (!box.MaterialId.HasValue || !allowedMaterialIds.Contains(box.MaterialId.Value))
                return BadRequest(new { message = "UOM's material is not on the order's allowed filling-material list|مادة وحدة القياس ليست ضمن قائمة مواد التعبئة المسموح بها للأمر" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // Split child to Scrap
                var nextNumber = (await _context.UOMs
       .Where(u => u.Kind == box.Kind)
       .Select(u => (long?)u.Number)
       .MaxAsync() ?? 0L) + 1;
                var scrapChild = new UOM
                {
                    Barcode = nextNumber.ToString("D8"),
                    Number = nextNumber,
                    Kind = box.Kind,
                    MaterialId = box.MaterialId,
                    ProductId = box.ProductId,
                    Lot = box.Lot,
                    Quantity = dto.Units,
                    LocationId = LocationIds.Scrap,
                    ShelfId = null,
                    ParentUomId = box.Id
                };
                _context.UOMs.Add(scrapChild);
                await _context.SaveChangesAsync();

                var fromLoc = box.LocationId;
                var fromShelf = box.ShelfId;
                box.Quantity -= dto.Units;

                _context.StockMoves.Add(new StockMove
                {
                    UomId = scrapChild.Id,
                    FromLocationId = fromLoc,
                    ToLocationId = LocationIds.Scrap,
                    FromShelfId = fromShelf,
                    ToShelfId = null,
                    Quantity = dto.Units,
                    MoveType = StockMoveTypes.Split,
                    SourceType = StockMoveSources.FillingOrder,
                    SourceId = order.Id,
                    Reason = string.IsNullOrWhiteSpace(dto.Reason) ? "Filling order scrap" : dto.Reason.Trim(),
                    MoveDate = DateTime.UtcNow,
                    UserId = CurrentUserId()
                });

                _context.FillingOrderScraps.Add(new FillingOrderScrap
                {
                    FillingOrderId = order.Id,
                    FillingMaterialUomId = box.Id,
                    Units = dto.Units,
                    Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
                    UserId = CurrentUserId(),
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "ScrapFillingForFillingOrder",
                    $"Scrapped {dto.Units} unit(s) from box {box.Barcode} on FO '{order.Number}'",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // FINISH FILLING
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/finish-filling")]
        public async Task<IActionResult> FinishFilling(
             int id,
             [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FinishFillingOrderDto? dto)
        {
            var order = await _context.FillingOrders
                 .Include(o => o.SellableProduct)
                 .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                     .ThenInclude(t => t.Lines)
                 .Include(o => o.Fills).ThenInclude(f => f.BigUom)
                 .Include(o => o.PackagingMaterials)
                 .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.InProgress)
                return Conflict(new { message = "Finish requires the order to be InProgress|الإنهاء يتطلب أن يكون الأمر قيد التنفيذ" });
            if (order.Fills.Count == 0)
                return Conflict(new { message = "No fills recorded|لا توجد تعبئات مسجلة" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var userId = CurrentUserId();

                // ---- Compute packaging material IDs early — the fill-into loop must skip these ----
                var packagingMatIds = order.PackagingMaterials.Select(p => p.MaterialId).ToList();

                // ---- Output product UOMs (one per fill) ----
                foreach (var fill in order.Fills)
                {
                    var nextNumber = (await _context.UOMs
                        .Where(u => u.Kind == UOMKinds.Product)
                        .Select(u => (long?)u.Number)
                        .MaxAsync() ?? 0L) + 1;
                    var outputUom = new UOM
                    {
                        Barcode = nextNumber.ToString("D8"),
                        Number = nextNumber,
                        Kind = UOMKinds.Product,
                        ProductId = order.SellableProductId,
                        Quantity = fill.UnitsInPack,
                        LocationId = LocationIds.ProductsReadyToSellQuarantine,
                        ShelfId = null,
                        ParentUomId = fill.BigUomId,
                        Lot = fill.BigUom?.Lot
                    };
                    _context.UOMs.Add(outputUom);
                    await _context.SaveChangesAsync();

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = outputUom.Id,
                        FromLocationId = LocationIds.ProductionFloor,
                        ToLocationId = LocationIds.ProductsReadyToSellQuarantine,
                        Quantity = outputUom.Quantity,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.FillingOrder,
                        SourceId = order.Id,
                        Reason = "Filling order: pack created",
                        MoveDate = DateTime.UtcNow,
                        UserId = userId
                    });

                    fill.OutputUomId = outputUom.Id;
                }

                // ---- Big UOMs: Qty=0 → Consumed; Qty>0 → back to ProductsProducedAccepted ----
                var bigIds = order.ReleaseOrders
                    .Where(r => r.TransferOrder != null && r.TransferOrder.Kind == UOMKinds.Product)
                    .SelectMany(r => r.TransferOrder!.Lines.Select(l => l.UomId))
                    .Distinct()
                    .ToList();

                foreach (var bigId in bigIds)
                {
                    var big = await _context.UOMs.FirstAsync(u => u.Id == bigId);
                    var fromLoc = big.LocationId;
                    var targetLoc = big.Quantity > 0
                        ? LocationIds.ProductsProducedAccepted
                        : LocationIds.Consumed;
                    big.LocationId = targetLoc;
                    big.ShelfId = null;

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = big.Id,
                        FromLocationId = fromLoc,
                        ToLocationId = targetLoc,
                        Quantity = Math.Max(big.Quantity, 0.001m),
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.FillingOrder,
                        SourceId = order.Id,
                        Reason = big.Quantity > 0
                            ? "Filling order: returned to ProductsProduced accepted"
                            : "Filling order: big UOM consumed",
                        MoveDate = DateTime.UtcNow,
                        UserId = userId
                    });

                    // If fully consumed → return the container(s) (gallon(s)) to FillingAccepted.
                    if (targetLoc == LocationIds.Consumed)
                    {
                        var containerLines = await _context.FillingReportLines
                            .Where(frl => frl.ProductUomId == bigId)
                            .ToListAsync();

                        foreach (var g in containerLines.GroupBy(frl => frl.FillingMaterialUomId))
                        {
                            var originalContainer = await _context.UOMs
                                .FirstOrDefaultAsync(u => u.Id == g.Key);
                            if (originalContainer is null) continue;

                            var gallonsUsed = g.Count();

                            var nextNumber = (await _context.UOMs
                                .Where(u => u.Kind == UOMKinds.Material)
                                .Select(u => (long?)u.Number)
                                .MaxAsync() ?? 0L) + 1;

                            var returnedContainer = new UOM
                            {
                                Barcode = nextNumber.ToString("D8"),
                                Number = nextNumber,
                                Kind = UOMKinds.Material,
                                MaterialId = originalContainer.MaterialId,
                                Lot = originalContainer.Lot,
                                Quantity = gallonsUsed,
                                LocationId = LocationIds.FillingAccepted,
                                ShelfId = null,
                                ParentUomId = originalContainer.Id
                            };
                            _context.UOMs.Add(returnedContainer);
                            await _context.SaveChangesAsync();

                            _context.StockMoves.Add(new StockMove
                            {
                                UomId = returnedContainer.Id,
                                FromLocationId = LocationIds.Consumed,
                                ToLocationId = LocationIds.FillingAccepted,
                                FromShelfId = null,
                                ToShelfId = null,
                                Quantity = returnedContainer.Quantity,
                                MoveType = StockMoveTypes.Manual,
                                SourceType = StockMoveSources.FillingOrder,
                                SourceId = order.Id,
                                Reason = "Filling order: container returned",
                                MoveDate = DateTime.UtcNow,
                                UserId = userId
                            });
                        }
                    }
                }

                // ---- Filling-material UOMs (fill-into + GetFilling additions) — EXCLUDING packaging ----
                var fillUomIds = order.ReleaseOrders
                    .Where(ro => ro.TransferOrder != null
                              && ro.TransferOrder.FromLocationId == LocationIds.FillingAccepted
                              && (!ro.TransferOrder.MaterialId.HasValue
                                  || !packagingMatIds.Contains(ro.TransferOrder.MaterialId.Value)))
                    .SelectMany(ro => ro.TransferOrder!.Lines.Select(l => l.UomId))
                    .Distinct()
                    .ToList();

                foreach (var uomId in fillUomIds)
                {
                    var uom = await _context.UOMs.FirstAsync(u => u.Id == uomId);
                    var fromLoc = uom.LocationId;

                    if (uom.Quantity > 0)
                    {
                        var nextNumber = (await _context.UOMs
                            .Where(u => u.Kind == UOMKinds.Material)
                            .Select(u => (long?)u.Number)
                            .MaxAsync() ?? 0L) + 1;
                        var child = new UOM
                        {
                            Barcode = nextNumber.ToString("D8"),
                            Number = nextNumber,
                            Kind = UOMKinds.Material,
                            MaterialId = uom.MaterialId,
                            Quantity = uom.Quantity,
                            LocationId = LocationIds.FillingAccepted,
                            ShelfId = null,
                            ParentUomId = uom.Id
                        };
                        _context.UOMs.Add(child);
                        await _context.SaveChangesAsync();

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = child.Id,
                            FromLocationId = LocationIds.VirtualFilling,
                            ToLocationId = LocationIds.FillingAccepted,
                            Quantity = child.Quantity,
                            MoveType = StockMoveTypes.Split,
                            SourceType = StockMoveSources.FillingOrder,
                            SourceId = order.Id,
                            Reason = "Filling order: unused filling returned",
                            MoveDate = DateTime.UtcNow,
                            UserId = userId
                        });

                        uom.Quantity = 0;
                    }

                    uom.LocationId = LocationIds.Consumed;
                    uom.ShelfId = null;

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = uom.Id,
                        FromLocationId = fromLoc,
                        ToLocationId = LocationIds.Consumed,
                        Quantity = 0.001m,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.FillingOrder,
                        SourceId = order.Id,
                        Reason = "Filling order: filling material consumed",
                        MoveDate = DateTime.UtcNow,
                        UserId = userId
                    });
                }

                // ---- Packaging UOMs — split based on reported usage ----
                var packagingUomIds = order.ReleaseOrders
                    .Where(r => r.TransferOrder != null
                             && r.TransferOrder.Kind == UOMKinds.Material
                             && r.TransferOrder.MaterialId.HasValue
                             && packagingMatIds.Contains(r.TransferOrder.MaterialId.Value))
                    .SelectMany(r => r.TransferOrder!.Lines.Select(l => l.UomId))
                    .Distinct()
                    .ToList();

                var usageByUom = (dto?.PackagingUsages ?? new List<PackagingUsageInputDto>())
                    .GroupBy(p => p.UomId)
                    .ToDictionary(g => g.Key, g => g.First().UsedQuantity);

                foreach (var uomId in packagingUomIds)
                {
                    var box = await _context.UOMs.FirstAsync(u => u.Id == uomId);
                    var fromLoc = box.LocationId;
                    var fromShelf = box.ShelfId;
                    var usedQty = usageByUom.GetValueOrDefault(uomId, 0m);

                    if (usedQty < 0 || usedQty > box.Quantity)
                        throw new InvalidOperationException(
                            $"Used quantity ({usedQty}) for packaging box {box.Barcode} must be between 0 and {box.Quantity}|الكمية المستخدمة ({usedQty}) لصندوق التعبئة والتغليف {box.Barcode} يجب أن تكون بين 0 و {box.Quantity}");

                    if (usedQty == 0)
                    {
                        box.LocationId = LocationIds.FillingAccepted;
                        box.ShelfId = null;

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLoc,
                            ToLocationId = LocationIds.FillingAccepted,
                            FromShelfId = fromShelf,
                            ToShelfId = null,
                            Quantity = box.Quantity,
                            MoveType = StockMoveTypes.Manual,
                            SourceType = StockMoveSources.FillingOrder,
                            SourceId = order.Id,
                            Reason = "Filling order: packaging unused, returned",
                            MoveDate = DateTime.UtcNow,
                            UserId = userId
                        });
                    }
                    else if (usedQty == box.Quantity)
                    {
                        box.LocationId = LocationIds.Consumed;
                        box.ShelfId = null;

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLoc,
                            ToLocationId = LocationIds.Consumed,
                            FromShelfId = fromShelf,
                            ToShelfId = null,
                            Quantity = box.Quantity,
                            MoveType = StockMoveTypes.Manual,
                            SourceType = StockMoveSources.FillingOrder,
                            SourceId = order.Id,
                            Reason = "Filling order: packaging used",
                            MoveDate = DateTime.UtcNow,
                            UserId = userId
                        });
                    }
                    else
                    {
                        var nextNumber = (await _context.UOMs
                            .Where(u => u.Kind == UOMKinds.Material)
                            .Select(u => (long?)u.Number)
                            .MaxAsync() ?? 0L) + 1;

                        var usedChild = new UOM
                        {
                            Barcode = nextNumber.ToString("D8"),
                            Number = nextNumber,
                            Kind = UOMKinds.Material,
                            MaterialId = box.MaterialId,
                            Lot = box.Lot,
                            Quantity = usedQty,
                            LocationId = LocationIds.Consumed,
                            ShelfId = null,
                            ParentUomId = box.Id
                        };
                        _context.UOMs.Add(usedChild);
                        await _context.SaveChangesAsync();

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = usedChild.Id,
                            FromLocationId = fromLoc,
                            ToLocationId = LocationIds.Consumed,
                            FromShelfId = fromShelf,
                            ToShelfId = null,
                            Quantity = usedQty,
                            MoveType = StockMoveTypes.Split,
                            SourceType = StockMoveSources.FillingOrder,
                            SourceId = order.Id,
                            Reason = "Filling order: packaging used",
                            MoveDate = DateTime.UtcNow,
                            UserId = userId
                        });

                        box.Quantity -= usedQty;
                        box.LocationId = LocationIds.FillingAccepted;
                        box.ShelfId = null;

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLoc,
                            ToLocationId = LocationIds.FillingAccepted,
                            FromShelfId = fromShelf,
                            ToShelfId = null,
                            Quantity = box.Quantity,
                            MoveType = StockMoveTypes.Manual,
                            SourceType = StockMoveSources.FillingOrder,
                            SourceId = order.Id,
                            Reason = "Filling order: packaging leftover, returned",
                            MoveDate = DateTime.UtcNow,
                            UserId = userId
                        });
                    }
                }

                order.Status = FillingOrderStatuses.Executed;

                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.FillingOrderReadyToStart, order.Id);

                await _notifications.NotifyRolesAsync(
                    new[] { "QA", "Quality Manager" },
                    $"Filling order {order.Number} finished — sellable boxes are in Ready-to-Sell quarantine awaiting QC/accepting|أمر التعبئة {order.Number} انتهى — صناديق المنتج الجاهز موجودة في حجر الجاهز بانتظار الفحص/الاستلام",
                    NotificationRelatedTypes.FillingOrderOutputInQuarantine,
                    relatedId: order.Id,
                    type: NotificationKinds.Info);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "FinishFillingOrder",
                    $"Finished filling order '{order.Number}' (Id: {order.Id}, {order.Fills.Count} pack(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (InvalidOperationException ex) { await tx.RollbackAsync(); return BadRequest(new { message = ex.Message }); }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // REPORT
        // ============================================================
        [HttpGet("{id}/report")]
        public async Task<IActionResult> Report(int id)
        {
            var order = await _context.FillingOrders
                .Include(o => o.AdditionalMaterials).ThenInclude(a => a.Material)
                .Include(o => o.Fills).ThenInclude(f => f.BigUom)
                .Include(o => o.Fills).ThenInclude(f => f.FillingMaterialUom)
                .Include(o => o.Scraps)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!)
                    .ThenInclude(t => t.Lines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });

            var totalPacks = order.Fills.Count;
            var totalUnits = order.Fills.Sum(f => f.UnitsInPack);
            var totalWeight = order.Fills.Sum(f => f.WeightConsumed);

            // Filling material usage per material
            var usageByMaterial = order.Fills
                .Where(f => f.FillingMaterialUom?.MaterialId != null)
                .GroupBy(f => f.FillingMaterialUom!.MaterialId!.Value)
                .Select(g => new
                {
                    MaterialId = g.Key,
                    UnitsUsed = g.Sum(f => f.UnitsInPack)
                }).ToList();

            var materialIds = usageByMaterial.Select(u => u.MaterialId).ToList();
            var materials = await _context.Materials
                .Where(m => materialIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id);

            var allowedIds = new HashSet<int> { order.FillingMaterialId };
            foreach (var am in order.AdditionalMaterials) allowedIds.Add(am.MaterialId);

            var fillingUsed = usageByMaterial.Select(u => new FillingMaterialUsageDto
            {
                MaterialId = u.MaterialId,
                MaterialNumber = materials.TryGetValue(u.MaterialId, out var m) ? m.MaterialNumber : string.Empty,
                MaterialNameEn = materials.TryGetValue(u.MaterialId, out var m2) ? m2.NameEn : string.Empty,
                MaterialNameAr = materials.TryGetValue(u.MaterialId, out var m3) ? m3.NameAr : string.Empty,
                UnitsUsed = u.UnitsUsed,
                IsInitial = u.MaterialId == order.FillingMaterialId
            }).ToList();

            var scrappedTotal = order.Scraps.Sum(s => s.Units);

            // Filling-material remaining at VirtualFilling (still usable if not finished)
            var fillUomIds = order.ReleaseOrders
               .Where(r => r.TransferOrder != null && r.TransferOrder.Kind == UOMKinds.Material)
               .SelectMany(r => r.TransferOrder!.Lines.Select(l => l.UomId))
               .Distinct()
               .ToList();
            var remainingFillUnits = fillUomIds.Count == 0
                ? 0m
                : await _context.UOMs
                    .Where(u => fillUomIds.Contains(u.Id) && u.LocationId == LocationIds.VirtualFilling)
                    .SumAsync(u => (decimal?)u.Quantity) ?? 0m;

            // Big UOM usage
            var bigUsage = order.Fills
                .GroupBy(f => f.BigUomId)
                .Select(g => new BigUomUsageDto
                {
                    UomId = g.Key,
                    Barcode = g.First().BigUom?.Barcode ?? string.Empty,
                    WeightConsumed = g.Sum(f => f.WeightConsumed),
                    WeightRemaining = g.First().BigUom?.Quantity ?? 0m,
                    PacksProduced = g.Count()
                }).ToList();

            return Ok(new FillingOrderReportDto
            {
                FillingOrderId = order.Id,
                Number = order.Number,
                TotalPacks = totalPacks,
                TotalSmallUnits = totalUnits,
                TotalWeightConsumed = totalWeight,
                TotalFillingUnitsUsed = totalUnits,
                TotalFillingUnitsRemaining = remainingFillUnits,
                TotalFillingUnitsScrapped = scrappedTotal,
                FillingMaterialsUsed = fillingUsed,
                BigUomUsage = bigUsage
            });
        }

        // ============================================================
        // UPDATE / READ / DELETE / STATUS
        // ============================================================
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateFillingOrderDto dto)
        {
            var order = await _context.FillingOrders
                .Include(o => o.AdditionalMaterials)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.New)
                return Conflict(new { message = "Only New filling orders can be edited|يمكن تعديل أوامر التعبئة الجديدة فقط" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;
            if (!string.IsNullOrWhiteSpace(dto.DepartmentName)) order.DepartmentName = dto.DepartmentName.Trim();
            if (dto.Split.HasValue && dto.Split.Value >= 1) order.Split = dto.Split.Value;
            if (dto.Notes != null) order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.AdditionalMaterialIds is not null)
            {
                var ids = dto.AdditionalMaterialIds.Distinct().ToList();
                if (ids.Count > 0)
                {
                    var mats = await _context.Materials
                        .Include(m => m.MaterialType)
                        .Where(m => ids.Contains(m.Id) && m.IsActive)
                        .ToListAsync();
                    if (mats.Count != ids.Count)
                        return BadRequest(new { message = "One or more additional materials do not exist or are inactive|مادة إضافية واحدة أو أكثر غير موجودة أو غير نشطة" });
                    var notFilling = mats.Where(m =>
                        !m.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                        && !m.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal)).ToList();
                    if (notFilling.Count > 0)
                        return BadRequest(new { message = "Some additional materials are not filling-type|بعض المواد الإضافية ليست من نوع تعبئة" });
                }
                _context.FillingOrderAdditionalMaterials.RemoveRange(order.AdditionalMaterials);
                _context.FillingOrderAdditionalMaterials.AddRange(ids.Select(mid => new FillingOrderAdditionalMaterial
                {
                    FillingOrderId = order.Id,
                    MaterialId = mid
                }));
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateFillingOrder",
                $"Updated filling order (Id: {order.Id})", HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] FillingOrderStatuses? status = null,
            [FromQuery] int? sellableProductId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.FillingOrders
                .Include(o => o.SellableProduct).ThenInclude(p => p.SourceProduct)
                .Include(o => o.FillingMaterial)
                .Include(o => o.PackagingMaterials).ThenInclude(p => p.Material)
                .Include(o => o.AdditionalMaterials).ThenInclude(a => a.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .Include(o => o.Fills).ThenInclude(f => f.BigUom)
                .Include(o => o.Fills).ThenInclude(f => f.FillingMaterialUom)
                .Include(o => o.Fills).ThenInclude(f => f.OutputUom)
                .Include(o => o.Scraps)
                .AsQueryable();

            if (status.HasValue) query = query.Where(o => o.Status == status.Value);
            if (sellableProductId.HasValue) query = query.Where(o => o.SellableProductId == sellableProductId.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var total = await ordered.CountAsync();
            var orders = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<FillingOrderResponseDto>
            {
                Items = orders.Select(ToDto).ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.FillingOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var order = await _context.FillingOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();
            await _audit.LogAsync(User, dto.IsActive ? "ActivateFillingOrder" : "DeactivateFillingOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} filling order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());
            return Ok(new { message = $"Filling order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر التعبئة {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.FillingOrders
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Filling order not found|أمر التعبئة غير موجود" });
            if (order.Status != FillingOrderStatuses.New)
                return Conflict(new { message = "Only New filling orders can be deleted|يمكن حذف أوامر التعبئة الجديدة فقط" });
            if (order.ReleaseOrders.Any(r => r.TransferOrder is not null
                                            && r.TransferOrder.Status != TransferOrderStatuses.New))
                return Conflict(new { message = "Cannot delete: one or more release orders are already in use|لا يمكن الحذف: أمر صرف واحد أو أكثر قيد الاستخدام بالفعل" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var releaseOrderIds = order.ReleaseOrders.Select(r => r.Id).ToList();
                var transferIds = order.ReleaseOrders.Where(r => r.TransferOrderId.HasValue)
                    .Select(r => r.TransferOrderId!.Value).ToList();
                _context.ReleaseOrders.RemoveRange(order.ReleaseOrders);
                if (transferIds.Count > 0)
                {
                    var transfers = await _context.TransferOrders.Where(t => transferIds.Contains(t.Id)).ToListAsync();
                    _context.TransferOrders.RemoveRange(transfers);
                }
                _context.FillingOrders.Remove(order);
                await _context.SaveChangesAsync();
                await _notifications.MarkRelatedDoneForIdsAsync(
                    NotificationRelatedTypes.ReleaseOrderDone, releaseOrderIds);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.FillingOrderReadyToStart, order.Id);
                await tx.CommitAsync();
                await _audit.LogAsync(User, "DeleteFillingOrder",
                    $"Deleted filling order '{order.Number}' (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());
                return Ok(new { message = "Filling order deleted successfully|تم حذف أمر التعبئة بنجاح" });
            }
            catch (DbUpdateException) { await tx.RollbackAsync(); return Conflict(await _context.GetDeleteConflictsAsync(order)); }
            catch { await tx.RollbackAsync(); throw; }
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private async Task<FillingOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.FillingOrders
                .Include(o => o.SellableProduct).ThenInclude(p => p.SourceProduct)
                .Include(o => o.FillingMaterial)
                .Include(o => o.PackagingMaterials).ThenInclude(p => p.Material)
                .Include(o => o.AdditionalMaterials).ThenInclude(a => a.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Product)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .Include(o => o.Fills).ThenInclude(f => f.BigUom)
                .Include(o => o.Fills).ThenInclude(f => f.FillingMaterialUom)
                .Include(o => o.Fills).ThenInclude(f => f.OutputUom)
                .Include(o => o.Scraps).ThenInclude(s => s.FillingMaterialUom)
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static FillingOrderResponseDto ToDto(FillingOrder o)
        {
            var (statusAr, statusEn) = o.Status.GetBilingualNames();
            return new FillingOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                DepartmentName = o.DepartmentName,
                SellableProductId = o.SellableProductId,
                SellableProductNumber = o.SellableProduct.ProductNumber,
                SellableProductNameEn = o.SellableProduct.NameEn,
                SellableProductNameAr = o.SellableProduct.NameAr,
                SellableProductWeight = o.SellableProduct.Weight ?? 0m,
                SourceProductId = o.SellableProduct.SourceProductId,
                SourceProductNameEn = o.SellableProduct.SourceProduct?.NameEn,
                SourceProductNameAr = o.SellableProduct.SourceProduct?.NameAr,
                FillingMaterialId = o.FillingMaterialId,
                FillingMaterialNumber = o.FillingMaterial.MaterialNumber,
                FillingMaterialNameEn = o.FillingMaterial.NameEn,
                FillingMaterialNameAr = o.FillingMaterial.NameAr,
                FillingMaterialUnits = o.FillingMaterialUnits,
                Split = o.Split,
                Status = o.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,
                Notes = o.Notes,
                IsActive = o.IsActive,
                AdditionalMaterials = o.AdditionalMaterials.Select(a => new FillingOrderAdditionalMaterialResponseDto
                {
                    MaterialId = a.MaterialId,
                    MaterialNumber = a.Material.MaterialNumber,
                    MaterialNameEn = a.Material.NameEn,
                    MaterialNameAr = a.Material.NameAr
                }).ToList(),
                ReleaseOrders = o.ReleaseOrders.Select(r => new ReleaseOrderResponseDto
                {
                    Id = r.Id,
                    Number = r.Number,
                    OrderDate = r.OrderDate,
                    Notes = r.Notes,
                    IsActive = r.IsActive,
                    TransferOrder = r.TransferOrder is null ? null : new TransferOrderResponseDto
                    {
                        Id = r.TransferOrder.Id,
                        Kind = r.TransferOrder.Kind,
                        KindNameEn = r.TransferOrder.Kind.GetBilingualNames().En,
                        KindNameAr = r.TransferOrder.Kind.GetBilingualNames().Ar,
                        FromLocationId = r.TransferOrder.FromLocationId,
                        FromLocationCode = r.TransferOrder.FromLocation?.Code ?? string.Empty,
                        ToLocationId = r.TransferOrder.ToLocationId,
                        ToLocationCode = r.TransferOrder.ToLocation?.Code ?? string.Empty,
                        MaterialId = r.TransferOrder.MaterialId,
                        MaterialNumber = r.TransferOrder.Material?.MaterialNumber ?? string.Empty,
                        MaterialNameEn = r.TransferOrder.Material?.NameEn ?? string.Empty,
                        MaterialNameAr = r.TransferOrder.Material?.NameAr ?? string.Empty,
                        ProductId = r.TransferOrder.ProductId,
                        ProductNumber = r.TransferOrder.Product?.ProductNumber ?? string.Empty,
                        ProductNameEn = r.TransferOrder.Product?.NameEn ?? string.Empty,
                        ProductNameAr = r.TransferOrder.Product?.NameAr ?? string.Empty,
                        Quantity = r.TransferOrder.Quantity,
                        SatisfiedQuantity = r.TransferOrder.Lines.Sum(l => l.Quantity),
                        Status = r.TransferOrder.Status,
                        StatusNameEn = r.TransferOrder.Status.GetBilingualNames().En,
                        StatusNameAr = r.TransferOrder.Status.GetBilingualNames().Ar,
                        ExecutedAt = r.TransferOrder.ExecutedAt,
                        Lines = r.TransferOrder.Lines.Select(l => new TransferOrderLineResponseDto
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
                }).ToList(),
                Fills = o.Fills.Select(f => new FillingOrderFillResponseDto
                {
                    Id = f.Id,
                    BigUomId = f.BigUomId,
                    BigUomBarcode = f.BigUom?.Barcode ?? string.Empty,
                    FillingMaterialUomId = f.FillingMaterialUomId,
                    FillingMaterialUomBarcode = f.FillingMaterialUom?.Barcode ?? string.Empty,
                    WeightConsumed = f.WeightConsumed,
                    UnitsInPack = f.UnitsInPack,
                    OutputUomId = f.OutputUomId,
                    OutputUomBarcode = f.OutputUom?.Barcode,
                    OutputUomLot = f.OutputUom?.Lot,
                    CreatedAt = f.CreatedAt
                }).ToList(),
                Scraps = o.Scraps.Select(s => new FillingOrderScrapResponseDto
                {
                    Id = s.Id,
                    FillingMaterialUomId = s.FillingMaterialUomId,
                    FillingMaterialUomBarcode = s.FillingMaterialUom?.Barcode ?? string.Empty,
                    Units = s.Units,
                    Reason = s.Reason,
                    CreatedAt = s.CreatedAt
                }).ToList(),
                PackagingMaterials = o.PackagingMaterials.Select(pm => new PackagingMaterialResponseDto
                {
                    MaterialId = pm.MaterialId,
                    MaterialNumber = pm.Material.MaterialNumber,
                    MaterialNameEn = pm.Material.NameEn,
                    MaterialNameAr = pm.Material.NameAr,
                    Uoms = o.ReleaseOrders
        .Where(r => r.TransferOrder != null
                 && r.TransferOrder.Kind == UOMKinds.Material
                 && r.TransferOrder.MaterialId == pm.MaterialId)
        .SelectMany(r => r.TransferOrder!.Lines.Select(l => new PackagingUomResponseDto
        {
            UomId = l.UomId,
            UomBarcode = l.Uom?.Barcode ?? string.Empty,
            Quantity = l.Uom?.Quantity ?? 0m
        }))
        .ToList()
                }).ToList()
            };
        }
    }
}