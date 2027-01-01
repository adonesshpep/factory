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
    [Route("api/manufacturingorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class ManufacturingOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly ITransferOrderService _transfer;
        private readonly INotificationService _notifications;

        public ManufacturingOrdersController(AppDbContext context, IAuditLogService audit, ITransferOrderService transfer, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _transfer = transfer;
            _notifications = notifications;
        }

        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateManufacturingOrderDto dto)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.IsActive);
            if (product is null)
                return BadRequest(new { message = "Product does not exist or is inactive|المنتج غير موجود أو غير نشط" });

            var filling = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.FillingMaterialId && m.IsActive);
            if (filling is null)
                return BadRequest(new { message = "Filling material does not exist or is inactive|مادة التعبئة غير موجود أو غير نشط" });
            if (!filling.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                && !filling.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                return BadRequest(new { message = "Selected material is not of material type 'filling'|المادة المحددة ليست من نوع مادة 'تعبئة'" });
            // Resolve protocol
            int? resolvedProtocolId = dto.ProtocolId ?? product.ProtocolId;
            if (resolvedProtocolId is null)
                return BadRequest(new { message = "No protocol provided and the product has no default protocol|لم يتم تحديد بروتوكول والمنتج لا يحتوي على بروتوكول افتراضي" });

            var protocol = await _context.Protocols
                .Include(p => p.StepType)
                .FirstOrDefaultAsync(p => p.Id == resolvedProtocolId.Value && p.IsActive);
            if (protocol is null)
                return BadRequest(new { message = "Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط" });
            if (!ManufacturingStepType.Matches(protocol.StepType))
                return BadRequest(new { message = "Protocol is not a manufacturing protocol|البروتوكول ليس بروتوكول تصنيع" });

            var protocolLocations = await _context.GetProtocolLocationsAsync(protocol.Id);
            if (protocolLocations.Count == 0)
                return BadRequest(new { message = "Protocol has no steps with virtual locations|البروتوكول لا يحتوي على خطوات بمواقع افتراضية" });
            var firstVLocation = protocolLocations[0];
            var departmentName = dto.DepartmentName?.Trim();
            if (string.IsNullOrWhiteSpace(departmentName))
                return BadRequest(new { message = "Department name is required|اسم القسم مطلوب" });

            var materialIds = dto.MaterialLines.Select(l => l.MaterialId).ToList();
            if (materialIds.Distinct().Count() != materialIds.Count)
                return BadRequest(new { message = "The same material cannot appear twice in one order|لا يمكن تكرار نفس المادة في أمر واحد" });

            var validMaterials = await _context.Materials
                .Where(m => materialIds.Contains(m.Id) && m.IsActive)
                .Select(m => m.Id).ToListAsync();
            var invalidIds = materialIds.Except(validMaterials).ToList();
            if (invalidIds.Count > 0)
                return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(", ", invalidIds)}|المواد غير موجودة أو غير نشطة: {string.Join(", ", invalidIds)}" });

            var i2Availability = await GetAvailableAsync(materialIds, LocationIds.PreparingAccepted);
            var byprodAvailability = await GetAvailableAsync(materialIds, LocationIds.ByproductsAccepted);

            foreach (var line in dto.MaterialLines)
            {
                var atI2 = i2Availability.GetValueOrDefault(line.MaterialId, 0m);
                var atByprod = byprodAvailability.GetValueOrDefault(line.MaterialId, 0m);
                var available = atI2 > 0 ? atI2 : atByprod;

                if (line.Quantity > available)
                    return BadRequest(new { message = $"Material {line.MaterialId} has only {available} available (requested {line.Quantity})|المادة {line.MaterialId} لا تحتوي إلا على {available} متاحة (المطلوب {line.Quantity})" });
            }

            var fillingAvailability = (await GetAvailableAsync(new[] { filling.Id }, LocationIds.FillingAccepted))
                .GetValueOrDefault(filling.Id, 0m);
            if (dto.FillingMaterialUnits > fillingAvailability)
                return BadRequest(new { message = $"Filling material has only {fillingAvailability} available in Filling Accepted (requested {dto.FillingMaterialUnits} units)|مادة التعبئة لا تحتوي إلا على {fillingAvailability} متاحة في مقبول التعبئة (المطلوب {dto.FillingMaterialUnits} وحدة)" });

            var lotCode = string.IsNullOrWhiteSpace(product.LotCode) ? product.NameEn : product.LotCode!;
            if (string.IsNullOrWhiteSpace(lotCode))
                return BadRequest(new { message = "Product has no lot code and no English name to fall back on|المنتج لا يحتوي على رمز تشغيلة أو اسم إنجليزي للاستخدام البديل" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "SELECT 1 FROM manufacturing_orders WITH (UPDLOCK, HOLDLOCK) WHERE ProductId = {0}",
                    new object[] { product.Id });

                var lot = await _context.AllocateAsync(product.Id, lotCode);

                var order = new ManufacturingOrder
                {
                    OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                    DepartmentName = departmentName,
                    ProductId = product.Id,
                    Lot = lot,
                    QuantityToManufacture = dto.QuantityToManufacture,
                    FillingMaterialId = filling.Id,
                    FillingMaterialUnits = dto.FillingMaterialUnits,
                    Status = ManufacturingOrderStatuses.New,
                    ProtocolId = protocol.Id,
                    Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                    MaterialLines = dto.MaterialLines.Select(l => new ManufacturingOrderMaterialLine
                    {
                        MaterialId = l.MaterialId,
                        Quantity = l.Quantity
                    }).ToList()
                };

                if (dto.Number.HasValue)
                    order.Number = dto.Number.Value;

                _context.ManufacturingOrders.Add(order);
                await _context.SaveChangesAsync();

                // Create one release order (with transfer order) per I2 material line.
                foreach (var line in order.MaterialLines)
                {
                    var atI2 = i2Availability.GetValueOrDefault(line.MaterialId, 0m);
                    var fromLocationId = atI2 > 0
                        ? LocationIds.PreparingAccepted
                        : LocationIds.ByproductsAccepted;

                    var transfer = await _transfer.CreateAsync(
                        fromLocationId,
                        firstVLocation.Id,
                        line.MaterialId,
                        line.Quantity,
                        allowOffFlowDestination: true);

                    _context.ReleaseOrders.Add(new ReleaseOrder
                    {
                        ManufacturingOrderId = order.Id,
                        TransferOrderId = transfer.Id
                    });
                }
                // Plus one release order for the filling material.
                var fillingTransfer = await _transfer.CreateAsync(
                    LocationIds.FillingAccepted,
                    LocationIds.VirtualFilling,      // was LocationIds.ProductionFloor
                    filling.Id,
                    dto.FillingMaterialUnits,
                    allowOffFlowDestination: true);

                _context.ReleaseOrders.Add(new ReleaseOrder
                {
                    ManufacturingOrderId = order.Id,
                    TransferOrderId = fillingTransfer.Id
                });

                var releaseOrderCount = order.MaterialLines.Count + 1;
                await _notifications.NotifyRolesAsync(
                    new[] { "Warehouse", "Warehouse Keeper" },
                    $"Manufacturing order {order.Number} created — set boxes/lines on its {releaseOrderCount} release orders|أمر التصنيع {order.Number} أُنشئ — يرجى تحديد الصناديق/الأسطر على أوامر الصرف الخاصة به ({releaseOrderCount})",
                    NotificationRelatedTypes.ReleaseOrdersNeedLines,
                    relatedId: order.Id,
                    type: NotificationKinds.Action);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CreateManufacturingOrder",
                    $"Created manufacturing order '{order.Number}' for product '{product.ProductNumber}' lot '{lot}' with {order.MaterialLines.Count + 1} release order(s) (Id: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(order.Id));
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "A manufacturing order with this number or lot already exists|أمر تصنيع بهذا الرقم أو التشغيلة موجود بالفعل" });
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
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/done")]
        public async Task<IActionResult> MarkDone(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.ReleaseOrders)
                    .ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.New)
                return Conflict(new { message = "Only New manufacturing orders can be marked as Done|يمكن تعليم أوامر التصنيع الجديدة كمكتملة فقط" });

            if (order.ReleaseOrders.Count == 0)
                return Conflict(new { message = "Manufacturing order has no release orders|أمر التصنيع لا يحتوي على أوامر صرف" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var ro in order.ReleaseOrders)
                {
                    if (ro.TransferOrderId is null)
                        throw new InvalidOperationException($"Release order {ro.Number} has no transfer order|أمر الصرف {ro.Number} لا يحتوي على أمر تحويل");

                    await _transfer.MarkDoneAsync(ro.TransferOrderId.Value);
                }

                order.Status = ManufacturingOrderStatuses.Done;

                foreach (var ro in order.ReleaseOrders)
                {
                    await _notifications.NotifyRolesAsync(
                        new[] { "Warehouse", "Warehouse Keeper" },
                        $"Manufacturing order {order.Number}: release order {ro.Number} is Done and ready to finish|أمر التصنيع {order.Number}: أمر الصرف {ro.Number} مكتمل وجاهز للإنهاء",
                        NotificationRelatedTypes.ReleaseOrderDone,
                        relatedId: ro.Id,
                        type: NotificationKinds.Action);
                }

                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ReleaseOrdersNeedLines, order.Id);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "MarkManufacturingOrderDone",
                    $"Marked manufacturing order '{order.Number}' Done (Id: {order.Id}, {order.ReleaseOrders.Count} release order(s) reserved)",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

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


        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.ReleaseOrders)
                    .ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });

            if (order.Status != ManufacturingOrderStatuses.Done)
                return Conflict(new { message = "Only Done manufacturing orders can be cancelled. Use Delete for New.|يمكن إلغاء أوامر التصنيع المكتملة فقط. استخدم الحذف للأوامر الجديدة." });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var ro in order.ReleaseOrders)
                {
                    if (ro.TransferOrderId is null || ro.TransferOrder is null) continue;

                    // In the Done state, every transfer should be Done. If anything
                    // already advanced (e.g., a release order finished partially),
                    // cancel is no longer safe — refuse.
                    if (ro.TransferOrder.Status != TransferOrderStatuses.Done)
                        throw new InvalidOperationException(
                            $"Release order '{ro.Number}' is not in the Done state and cannot be safely cancelled|أمر الصرف '{ro.Number}' ليس في الحالة المكتملة ولا يمكن إلغاؤه بأمان");

                    await _transfer.CancelAsync(ro.TransferOrderId.Value);
                }

                order.Status = ManufacturingOrderStatuses.Cancelled;
                await _notifications.MarkRelatedDoneForIdsAsync(
                    NotificationRelatedTypes.ReleaseOrderDone,
                    order.ReleaseOrders.Select(r => r.Id));
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ReleaseOrdersNeedLines, order.Id);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingOrderReadyToStart, order.Id);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingStepReady, order.Id);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "CancelManufacturingOrder",
                    $"Cancelled manufacturing order '{order.Number}' (Id: {order.Id}, {order.ReleaseOrders.Count} release order(s) released)",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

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
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/start")]
        public async Task<IActionResult> Start(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.ReleaseOrders)
                    .ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.Done)
                return Conflict(new { message = "Only Done manufacturing orders can be started|يمكن بدء أوامر التصنيع المكتملة فقط" });

            if (order.ReleaseOrders.Count == 0)
                return Conflict(new { message = "Manufacturing order has no release orders|أمر التصنيع لا يحتوي على أوامر صرف" });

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

            order.Status = ManufacturingOrderStatuses.InProgress;

            var startProtocolLocations = order.ProtocolId.HasValue
                ? await _context.GetProtocolLocationsAsync(order.ProtocolId.Value)
                : new List<Location>();
            var startStepLoc = startProtocolLocations.FirstOrDefault();

            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.ManufacturingOrderReadyToStart, order.Id);
            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.ManufacturingStepReady, order.Id);
            await _notifications.NotifyRolesAsync(
                new[] { "Production" },
                startStepLoc is not null
                    ? $"Manufacturing order {order.Number} started — ready for {startStepLoc.NameEn} step|أمر التصنيع {order.Number} بدأ — جاهز لخطوة {startStepLoc.NameAr}"
                    : $"Manufacturing order {order.Number} started — ready for the first production step|أمر التصنيع {order.Number} بدأ — جاهز لخطوة الإنتاج الأولى",
                NotificationRelatedTypes.ManufacturingStepReady,
                relatedId: order.Id,
                type: NotificationKinds.Action);

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "StartManufacturingOrder",
                $"Started manufacturing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }
        [HttpGet("{id}/filling-availability")]
        public async Task<IActionResult> FillingAvailability(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.FillingReport)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.InProgress)
                return Conflict(new { message = "Filling is only available while the order is InProgress|التعبئة متاحة فقط عندما يكون الأمر قيد التنفيذ" });

            if (order.FillingReport is not null)
            {
                return Ok(new
                {
                    productWeight = order.FillingReport.RemainingProductWeight,
                    impurityWeight = order.FillingReport.RemainingImpurityWeight,
                    sedimentaryWeight = order.FillingReport.RemainingSedimentaryWeight
                });
            }

            var totals = await GetStepBeforeFillingTotalsAsync(order);
            if (totals is null)
                return Conflict(new { message = "Could not determine the step before filling for this protocol|تعذر تحديد الخطوة السابقة للتعبئة لهذا البروتوكول" });

            return Ok(new
            {
                productWeight = totals.Value.ProductWeight,
                impurityWeight = totals.Value.ImpurityWeight,
                sedimentaryWeight = totals.Value.SedimentaryWeight
            });
        }
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/get-filling")]
        public async Task<IActionResult> GetFilling(int id, GetFillingDto dto)
        {
            var order = await _context.ManufacturingOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.InProgress)
                return Conflict(new { message = "Get-Filling is only available while the order is InProgress|الحصول على التعبئة متاح فقط عندما يكون الأمر قيد التنفيذ" });

            var material = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.FillingMaterialId && m.IsActive);
            if (material is null)
                return BadRequest(new { message = "Filling material does not exist or is inactive|مادة التعبئة غير موجود أو غير نشط" });
            if (!material.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                && !material.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                return BadRequest(new { message = "Selected material is not of material type 'filling'|المادة المحددة ليست من نوع مادة 'تعبئة'" });

            var uomIds = dto.Lines.Select(l => l.UomId).ToList();
            if (uomIds.Distinct().Count() != uomIds.Count)
                return BadRequest(new { message = "The same UOM cannot appear twice|لا يمكن تكرار وحدة القياس نفسها" });

            // Validate each UOM belongs to this material, is in Filling Accepted, and has enough quantity.
            foreach (var line in dto.Lines)
            {
                var box = await _context.UOMs
                    .FirstOrDefaultAsync(u => u.Id == line.UomId);
                if (box is null)
                    return BadRequest(new { message = $"Box {line.UomId} does not exist|الصندوق {line.UomId} غير موجود" });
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
                    material.Id,
                    dto.Lines.Sum(l => l.Quantity),
                    allowOffFlowDestination: true);

                await _transfer.SetLinesAsync(transfer.Id,
                    dto.Lines.Select(l => (l.UomId, l.Quantity)));

                await _transfer.MarkDoneAsync(transfer.Id);

                var release = new ReleaseOrder
                {
                    ManufacturingOrderId = order.Id,
                    TransferOrderId = transfer.Id,
                    Notes = "Filling material requested during filling step"
                };
                _context.ReleaseOrders.Add(release);
                await _context.SaveChangesAsync();

                await _transfer.FinishAsync(transfer.Id,
                    dto.Lines.Select(l => l.UomId));

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "GetFilling",
                    $"Requested filling material {material.MaterialNumber} for MO {order.Number} (ReleaseOrder: {release.Number}, {dto.Lines.Count} line(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { releaseOrderId = release.Id, transferOrderId = transfer.Id });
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
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/fill")]
        public async Task<IActionResult> Fill(int id, FillDto dto)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.Product)
                .Include(o => o.FillingReport)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.InProgress)
                return Conflict(new { message = "Fill is only available while the order is InProgress|التعبئة متاحة فقط عندما يكون الأمر قيد التنفيذ" });

            var box = await _context.UOMs.FirstOrDefaultAsync(u => u.Id == dto.FillingMaterialUomId);
            if (box is null) return BadRequest(new { message = "Filling material UOM not found|وحدة قياس مادة التعبئة غير موجودة" });
            if (box.Kind != UOMKinds.Material) return BadRequest(new { message = "UOM is not a material box|وحدة القياس ليست صندوق مادة" });
            if (box.LocationId != LocationIds.VirtualFilling)
                return BadRequest(new { message = "UOM is not in Virtual Filling|وحدة القياس ليست في موقع التعبئة الافتراضي" });
            if (box.Quantity < 1)
                return Conflict(new { message = "This UOM has no units left|لا توجد وحدات متبقية في وحدة القياس هذه" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                if (order.FillingReport is null)
                {
                    var totals = await GetStepBeforeFillingTotalsAsync(order);
                    if (totals is null)
                        throw new InvalidOperationException("Could not determine the step before filling|تعذر تحديد الخطوة السابقة للتعبئة");

                    var report = new FillingReport
                    {
                        ManufacturingOrderId = order.Id,
                        RemainingProductWeight = totals.Value.ProductWeight,
                        RemainingImpurityWeight = totals.Value.ImpurityWeight,
                        RemainingSedimentaryWeight = totals.Value.SedimentaryWeight,
                        WorkerId = dto.WorkerId,
                        UserId = CurrentUserId(),
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.FillingReports.Add(report);
                    await _context.SaveChangesAsync();
                    order.FillingReport = report;
                }

                var report2 = order.FillingReport;

                if (dto.ProductWeight > report2.RemainingProductWeight)
                    throw new InvalidOperationException(
                        $"Only {report2.RemainingProductWeight} product weight remains|لا يتبقى من وزن المنتج سوى {report2.RemainingProductWeight}");

                // NEW — always create a fresh line
                var line = new FillingReportLine
                {
                    FillingReportId = report2.Id,
                    FillingMaterialUomId = box.Id,
                    ProductWeight = dto.ProductWeight
                };
                _context.FillingReportLines.Add(line);

                report2.RemainingProductWeight -= dto.ProductWeight;
                box.Quantity -= 1;

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "Fill",
                    $"Filled 1 unit of box {box.Barcode} for MO {order.Number} (Product: {dto.ProductWeight})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new
                {
                    remaining = new { productWeight = report2.RemainingProductWeight }
                });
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
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("{id}/finish-filling")]
        public async Task<IActionResult> FinishFilling(int id)
        {
            var order = await _context.ManufacturingOrders
              .Include(o => o.Product)
              .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                  .ThenInclude(t => t.Lines)
              .Include(o => o.FillingReport).ThenInclude(r => r!.Lines)
                  .ThenInclude(l => l.ProductUom).ThenInclude(u => u!.Location)   // ← new
              .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.InProgress)
                return Conflict(new { message = "Finish-Filling requires the order to be InProgress|إنهاء التعبئة يتطلب أن يكون الأمر قيد التنفيذ" });
            if (order.FillingReport is null || order.FillingReport.Lines.Count == 0)
                return Conflict(new { message = "No fill actions have been recorded|لا توجد عمليات تعبئة مسجلة" });

            var report = order.FillingReport;

            if (report.RemainingProductWeight > 0)
                return Conflict(new { message = "Filling is not complete; product weight remaining must be zero|التعبئة غير مكتملة؛ يجب أن يكون الوزن المتبقي للمنتج صفراً" });

            // Defense-in-depth: if the product has non-zero impurity/sedimentary but no material configured, reject.
            var byproductError = ByproductMaterials.Validate(
                order.Product,
                report.RemainingImpurityWeight,
                report.RemainingSedimentaryWeight);
            if (byproductError is not null)
                return BadRequest(new { message = byproductError });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // Per-line: create product UOM + consume the filling-material UOM.
                foreach (var line in report.Lines)
                {
                    // Create product UOM.
                    var productBox = new UOM
                    {
                        Barcode = await AllocateBarcodeAsync(UOMKinds.Product),
                        Number = await AllocateUomNumberAsync(UOMKinds.Product),
                        Kind = UOMKinds.Product,
                        ProductId = order.ProductId,
                        Quantity = line.ProductWeight,
                        LocationId = LocationIds.ProductsProducedQuarantine,
                        Lot = order.Lot
                    };
                    _context.UOMs.Add(productBox);
                    await _context.SaveChangesAsync();

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = productBox.Id,
                        FromLocationId = LocationIds.ProductionFloor,
                        ToLocationId = LocationIds.ProductsProducedQuarantine,
                        Quantity = productBox.Quantity,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = "Filling finished: product created",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });

                    line.ProductUomId = productBox.Id;

                    // Consume the filling-material UOM (Quantity was already decremented per Fill).
                    var fillBox = await _context.UOMs.FirstAsync(u => u.Id == line.FillingMaterialUomId);
                    if (fillBox.Quantity > 0)
                    {
                        // Remaining units go back to Filling Accepted as a split child.
                        var child = new UOM
                        {
                            Barcode = await AllocateBarcodeAsync(UOMKinds.Material),   // was ()
                            Number = await AllocateUomNumberAsync(UOMKinds.Material),  // was ()
                            Kind = UOMKinds.Material,
                            MaterialId = fillBox.MaterialId,
                            Quantity = fillBox.Quantity,
                            LocationId = LocationIds.FillingAccepted,
                            ParentUomId = fillBox.Id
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
                            SourceType = StockMoveSources.ManufacturingStep,
                            SourceId = order.Id,
                            Reason = "Filling finished: unused units returned",
                            MoveDate = DateTime.UtcNow,
                            UserId = CurrentUserId()
                        });

                        fillBox.Quantity = 0;
                    }

                    // Move the filling-material UOM to Consumed, quantity preserved.
                    var fromLoc = fillBox.LocationId;
                    fillBox.LocationId = LocationIds.Consumed;
                    fillBox.ShelfId = null;

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = fillBox.Id,
                        FromLocationId = fromLoc,
                        ToLocationId = LocationIds.Consumed,
                        Quantity = 0.001m,   // must be > 0 per check constraint
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = "Filling finished: filling material consumed",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });
                }

                // One aggregate impurity UOM for the whole order.
                if (report.RemainingImpurityWeight > 0 && order.Product.ImpurityMaterialId.HasValue)
                {
                    var impurityBox = new UOM
                    {
                        Barcode = await AllocateBarcodeAsync(UOMKinds.Material),
                        Number = await AllocateUomNumberAsync(UOMKinds.Material),
                        Kind = UOMKinds.Material,
                        MaterialId = order.Product.ImpurityMaterialId.Value,
                        Quantity = report.RemainingImpurityWeight,
                        LocationId = LocationIds.ByproductsQuarantine,
                        Lot = order.Lot
                    };
                    _context.UOMs.Add(impurityBox);
                    await _context.SaveChangesAsync();

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = impurityBox.Id,
                        FromLocationId = LocationIds.ProductionFloor,
                        ToLocationId = LocationIds.ByproductsQuarantine,
                        Quantity = impurityBox.Quantity,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = "Filling finished: impurity created",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });
                }

                // One aggregate sedimentary UOM for the whole order.
                if (report.RemainingSedimentaryWeight > 0 && order.Product.SedimentaryMaterialId.HasValue)
                {
                    var sedBox = new UOM
                    {
                        Barcode = await AllocateBarcodeAsync(UOMKinds.Material),
                        Number = await AllocateUomNumberAsync(UOMKinds.Material),
                        Kind = UOMKinds.Material,
                        MaterialId = order.Product.SedimentaryMaterialId.Value,
                        Quantity = report.RemainingSedimentaryWeight,
                        LocationId = LocationIds.ByproductsQuarantine,
                        Lot = order.Lot
                    };
                    _context.UOMs.Add(sedBox);
                    await _context.SaveChangesAsync();

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = sedBox.Id,
                        FromLocationId = LocationIds.ProductionFloor,
                        ToLocationId = LocationIds.ByproductsQuarantine,
                        Quantity = sedBox.Quantity,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = "Filling finished: sedimentary created",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });
                }

                // Move the original manufacturing source UOMs to Consumed (quantity preserved).
                foreach (var ro in order.ReleaseOrders)
                {
                    if (ro.TransferOrderId is null || ro.TransferOrder is null) continue;
                    if (ro.TransferOrder.FromLocationId == LocationIds.FillingAccepted) continue;  // filling RO

                    var lineUomIds = await _context.TransferOrderLines
                        .Where(l => l.TransferOrderId == ro.TransferOrderId.Value)
                        .Select(l => l.UomId)
                        .ToListAsync();

                    foreach (var uomId in lineUomIds)
                    {
                        var box = await _context.UOMs.FirstAsync(u => u.Id == uomId);
                        var fromLoc = box.LocationId;
                        box.LocationId = LocationIds.Consumed;
                        box.ShelfId = null;

                        _context.StockMoves.Add(new StockMove
                        {
                            UomId = box.Id,
                            FromLocationId = fromLoc,
                            ToLocationId = LocationIds.Consumed,
                            Quantity = 0.001m,
                            MoveType = StockMoveTypes.Manual,
                            SourceType = StockMoveSources.ManufacturingStep,
                            SourceId = order.Id,
                            Reason = "Manufacturing finished: source box consumed",
                            MoveDate = DateTime.UtcNow,
                            UserId = CurrentUserId()
                        });
                    }
                }
                // Unused filling material at VirtualFilling → return leftover to FillingAccepted
                var fillingUomIds = order.ReleaseOrders
                    .Where(ro => ro.TransferOrder != null
                              && ro.TransferOrder.FromLocationId == LocationIds.FillingAccepted)
                    .SelectMany(ro => ro.TransferOrder!.Lines.Select(l => l.UomId))
                    .Distinct()
                    .ToList();

                foreach (var uomId in fillingUomIds)
                {
                    var u = await _context.UOMs.FirstAsync(x => x.Id == uomId);
                    if (u.LocationId != LocationIds.VirtualFilling) continue;   // already consumed/split
                    if (u.Quantity > 0)
                    {
                        var nextNumber = (await _context.UOMs
     .Where(x => x.Kind == u.Kind)
     .Select(x => (long?)x.Number)
     .MaxAsync() ?? 0L) + 1;    
                        var child = new UOM
                        {
                            Barcode = nextNumber.ToString("D8"),
                            Number = nextNumber,
                            Kind = u.Kind,
                            MaterialId = u.MaterialId,
                            Quantity = u.Quantity,
                            LocationId = LocationIds.FillingAccepted,
                            ShelfId = null,
                            ParentUomId = u.Id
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
                            SourceType = StockMoveSources.ManufacturingStep,
                            SourceId = order.Id,
                            Reason = "Filling finished: unused filling material returned",
                            MoveDate = DateTime.UtcNow,
                            UserId = CurrentUserId()
                        });

                        u.Quantity = 0;
                    }
                    var fromLoc = u.LocationId;
                    u.LocationId = LocationIds.Consumed;
                    u.ShelfId = null;
                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = u.Id,
                        FromLocationId = fromLoc,
                        ToLocationId = LocationIds.Consumed,
                        Quantity = 0.001m,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = "Filling finished: filling material consumed",
                        MoveDate = DateTime.UtcNow,
                        UserId = CurrentUserId()
                    });
                }

                order.Status = ManufacturingOrderStatuses.Executed;

                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingStepReady, order.Id);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingOrderReadyToStart, order.Id);

                await _notifications.NotifyRolesAsync(
                    new[] { "QA", "Quality Manager" },
                    $"MO {order.Number} finished filling — output boxes (lot {order.Lot}) are in quarantine awaiting QC/accepting|أمر التصنيع {order.Number} أنهى التعبئة — صناديق الإنتاج (تشغيلة {order.Lot}) موجودة في الحجر بانتظار الفحص/الاستلام",
                    NotificationRelatedTypes.ManufacturingOrderOutputInQuarantine,
                    relatedId: order.Id,
                    type: NotificationKinds.Info);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "FinishFilling",
                    $"Finished filling for manufacturing order '{order.Number}' (Id: {order.Id}, {report.Lines.Count} line(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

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
        [HttpGet("{id}/byproducts")]
        public async Task<IActionResult> Byproducts(int id)
        {
            var order = await _context.ManufacturingOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });

            // Byproduct UOMs are those whose creation move targeted ByproductsQuarantine (61)
            // with SourceType = ManufacturingStep and SourceId = this MO.
            var uomIds = await _context.StockMoves
                .Where(m => m.SourceType == StockMoveSources.ManufacturingStep
                         && m.SourceId == id
                         && m.ToLocationId == LocationIds.ByproductsQuarantine)
                .Select(m => m.UomId)
                .Distinct()
                .ToListAsync();

            if (uomIds.Count == 0) return Ok(Array.Empty<UomListItemDto>());

            var boxes = await _context.UOMs
                .Include(u => u.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Shelf).ThenInclude(s => s!.Location).ThenInclude(l => l.Inventory)
                .Include(u => u.Material)
                .Include(u => u.Product)
                .Where(u => uomIds.Contains(u.Id))
                .ToListAsync();

            return Ok(boxes.Select(b => new UomListItemDto
            {
                Id = b.Id,
                Barcode = b.Barcode,
                Kind = b.Kind,
                MaterialId = b.MaterialId,
                MaterialNumber = b.Material?.MaterialNumber,
                MaterialNameEn = b.Material?.NameEn,
                MaterialNameAr = b.Material?.NameAr,
                ProductId = b.ProductId,
                ProductNumber = b.Product?.ProductNumber,
                ProductNameEn = b.Product?.NameEn,
                ProductNameAr = b.Product?.NameAr,
                Quantity = b.Quantity,
                LocationId = b.LocationId,
                LocationCode = b.Location.Code,
                InventoryId = b.Location.InventoryId,
                InventoryCode = b.Location.Inventory?.Code,
                Zone = b.Location.Zone,
                ShelfId = b.ShelfId,
                ShelfLabel = b.Shelf is null ? null : ShelfLabel(b.Shelf)
            }).ToList());
        }

        private static string? ShelfLabel(Shelf s) =>
            $"{s.Location.Inventory!.Code}-{(s.Location.Zone switch { InventoryZones.Quarantine => "A", InventoryZones.Accepted => "B", _ => "C" })}{s.Number}";
       
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateManufacturingOrderDto dto)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.MaterialLines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.New)
                return Conflict(new { message = "Only New manufacturing orders can be edited|يمكن تعديل أوامر التصنيع الجديدة فقط" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;

            if (!string.IsNullOrWhiteSpace(dto.DepartmentName))
                order.DepartmentName = dto.DepartmentName.Trim();

            if (dto.QuantityToManufacture.HasValue)
                order.QuantityToManufacture = dto.QuantityToManufacture.Value;

            if (dto.FillingMaterialId.HasValue)
            {
                var filling = await _context.Materials
                    .Include(m => m.MaterialType)
                    .FirstOrDefaultAsync(m => m.Id == dto.FillingMaterialId.Value && m.IsActive);
                if (filling is null)
                    return BadRequest(new { message = "Filling material does not exist or is inactive|مادة التعبئة غير موجود أو غير نشط" });
                if (!filling.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                    && !filling.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                    return BadRequest(new { message = "Selected material is not of material type 'filling'|المادة المحددة ليست من نوع مادة 'تعبئة'" });
                order.FillingMaterialId = filling.Id;
            }

            if (dto.FillingMaterialUnits.HasValue)
            {
                var fillingAvailable = (await GetAvailableAsync(new[] { order.FillingMaterialId }, LocationIds.FillingAccepted))
                    .GetValueOrDefault(order.FillingMaterialId, 0m);
                if (dto.FillingMaterialUnits.Value > fillingAvailable)
                    return BadRequest(new { message = $"Filling material has only {fillingAvailable} available in Filling Accepted|مادة التعبئة لا تحتوي إلا على {fillingAvailable} متاحة في مقبول التعبئة" });
                order.FillingMaterialUnits = dto.FillingMaterialUnits.Value;
            }

            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.MaterialLines is not null)
            {
                var materialIds = dto.MaterialLines.Select(l => l.MaterialId).ToList();
                if (materialIds.Distinct().Count() != materialIds.Count)
                    return BadRequest(new { message = "The same material cannot appear twice in one order|لا يمكن تكرار نفس المادة في أمر واحد" });

                var validMaterials = await _context.Materials
                    .Where(m => materialIds.Contains(m.Id) && m.IsActive)
                    .Select(m => m.Id).ToListAsync();
                var invalidIds = materialIds.Except(validMaterials).ToList();
                if (invalidIds.Count > 0)
                    return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(", ", invalidIds)}|المواد غير موجودة أو غير نشطة: {string.Join(", ", invalidIds)}" });

                var availability = await GetAvailableAsync(materialIds, LocationIds.PreparingAccepted);
                var byprodAvailability = await GetAvailableAsync(materialIds, LocationIds.ByproductsAccepted);

                foreach (var line in dto.MaterialLines)
                {
                    var atI2 = availability.GetValueOrDefault(line.MaterialId, 0m);
                    var atByprod = byprodAvailability.GetValueOrDefault(line.MaterialId, 0m);
                    var available = atI2 > 0 ? atI2 : atByprod;

                    if (line.Quantity > available)
                        return BadRequest(new { message = $"Material {line.MaterialId} has only {available} available|المادة {line.MaterialId} لا تحتوي إلا على {available} متاحة" });
                }

                _context.ManufacturingOrderMaterialLines.RemoveRange(order.MaterialLines);
                _context.ManufacturingOrderMaterialLines.AddRange(
                    dto.MaterialLines.Select(l => new ManufacturingOrderMaterialLine
                    {
                        ManufacturingOrderId = order.Id,
                        MaterialId = l.MaterialId,
                        Quantity = l.Quantity
                    }));
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateManufacturingOrder",
                $"Updated manufacturing order (Id: {order.Id}, Number: {order.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] ManufacturingOrderStatuses? status = null,
            [FromQuery] int? productId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.ManufacturingOrders
                .Include(o => o.Product)
                .Include(o => o.FillingMaterial)
                .Include(o => o.MaterialLines).ThenInclude(l => l.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .AsQueryable();

            if (status.HasValue) query = query.Where(o => o.Status == status.Value);
            if (productId.HasValue) query = query.Where(o => o.ProductId == productId.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var totalCount = await ordered.CountAsync();
            var orders = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<ManufacturingOrderResponseDto>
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
            var exists = await _context.ManufacturingOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.ManufacturingOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateManufacturingOrder" : "DeactivateManufacturingOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} manufacturing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Manufacturing order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر التصنيع {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.New)
                return Conflict(new { message = "Only New manufacturing orders can be deleted|يمكن حذف أوامر التصنيع الجديدة فقط" });

            if (order.ReleaseOrders.Any(r => r.TransferOrder is not null
                                             && r.TransferOrder.Status != TransferOrderStatuses.New))
                return Conflict(new { message = "Cannot delete: one or more release orders have already been Done or Executed|لا يمكن الحذف: أمر صرف واحد أو أكثر تم تعليمه كمكتمل أو منفذ بالفعل" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var releaseOrderIds = order.ReleaseOrders.Select(r => r.Id).ToList();
                var transferOrderIds = order.ReleaseOrders
                    .Where(r => r.TransferOrderId.HasValue)
                    .Select(r => r.TransferOrderId!.Value)
                    .ToList();

                _context.ReleaseOrders.RemoveRange(order.ReleaseOrders);
                if (transferOrderIds.Count > 0)
                {
                    var transfers = await _context.TransferOrders
                        .Where(t => transferOrderIds.Contains(t.Id))
                        .ToListAsync();
                    _context.TransferOrders.RemoveRange(transfers);
                }

                _context.ManufacturingOrders.Remove(order);

                await _context.SaveChangesAsync();
                await _notifications.MarkRelatedDoneForIdsAsync(
                    NotificationRelatedTypes.ReleaseOrderDone, releaseOrderIds);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ReleaseOrdersNeedLines, order.Id);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingOrderReadyToStart, order.Id);
                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingStepReady, order.Id);
                await tx.CommitAsync();

                await _audit.LogAsync(User, "DeleteManufacturingOrder",
                    $"Deleted manufacturing order '{order.Number}' (Id: {order.Id}, {releaseOrderIds.Count} release order(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { message = "Manufacturing order deleted successfully|تم حذف أمر التصنيع بنجاح" });
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync();
                var payload = await _context.GetDeleteConflictsAsync(order);
                return Conflict(payload);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        [HttpGet("filling-stock/{materialId}")]
        public async Task<IActionResult> FillingStock(int materialId)
        {
            var material = await _context.Materials
                .FirstOrDefaultAsync(m => m.Id == materialId);
            if (material is null) return NotFound(new { message = "Material not found|المادة غير موجود" });

            var available = (await GetAvailableAsync(new[] { materialId }, LocationIds.FillingAccepted))
                .GetValueOrDefault(materialId, 0m);

            return Ok(new MaterialAvailabilityDto
            {
                MaterialId = material.Id,
                MaterialNumber = material.MaterialNumber,
                MaterialNameEn = material.NameEn,
                MaterialNameAr = material.NameAr,
                AvailableQuantity = available
            });
        }

        [HttpGet("i2-stock/{materialId}")]
        public async Task<IActionResult> I2Stock(int materialId)
        {
            var material = await _context.Materials.FirstOrDefaultAsync(m => m.Id == materialId);
            if (material is null) return NotFound(new { message = "Material not found|المادة غير موجود" });

            var atI2 = (await GetAvailableAsync(new[] { materialId }, LocationIds.PreparingAccepted))
                .GetValueOrDefault(materialId, 0m);
            var atByprod = (await GetAvailableAsync(new[] { materialId }, LocationIds.ByproductsAccepted))
                .GetValueOrDefault(materialId, 0m);

            // Material lives in one zone only — return whichever has it
            var available = atI2 > 0 ? atI2 : atByprod;

            return Ok(new MaterialAvailabilityDto
            {
                MaterialId = material.Id,
                MaterialNumber = material.MaterialNumber,
                MaterialNameEn = material.NameEn,
                MaterialNameAr = material.NameAr,
                AvailableQuantity = available
            });
        }
        // ---------------------------------------------------------------
        // step completions
        // ---------------------------------------------------------------

        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-cold-press")]
        public async Task<IActionResult> CompleteColdPress(int id, ColdPressStepDto dto) =>
     await CompleteStepCoreAsync(
         id, LocationIds.VirtualColdPress, "ColdPress",
         dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
         dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
         dto.ManufacturingSampleId, dto.SedimentarySampleId, null, dto.Notes,
         async (order, userId) =>
         {
             _context.ColdPressReports.Add(new ColdPressReport
             {
                 ManufacturingOrderId = order.Id,
                 Temperature = dto.Temperature,
                 HumidityPercentage = dto.HumidityPercentage,
                 ImpurityWeight = dto.ImpurityWeight,
                 SedimentaryWeight = dto.SedimentaryWeight,
                 ProductWeight = dto.ProductWeight,
                 ManufacturingSampleId = dto.ManufacturingSampleId,
                 SedimentarySampleId = dto.SedimentarySampleId,
                 WorkerId = dto.WorkerId,
                 Notes = dto.Notes,
                 UserId = userId,
                 CreatedAt = DateTime.UtcNow
             });
             await Task.CompletedTask;
         });
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-press")]
        public async Task<IActionResult> CompletePress(int id, PressStepDto dto) =>
     await CompleteStepCoreAsync(
         id, LocationIds.VirtualPress, "Press",
         dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
         dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
         dto.ManufacturingSampleId, dto.SedimentarySampleId, null, dto.Notes,
         async (order, userId) =>
         {
             _context.PressReports.Add(new PressReport
             {
                 ManufacturingOrderId = order.Id,
                 Temperature = dto.Temperature,
                 HumidityPercentage = dto.HumidityPercentage,
                 ImpurityWeight = dto.ImpurityWeight,
                 SedimentaryWeight = dto.SedimentaryWeight,
                 ProductWeight = dto.ProductWeight,
                 ManufacturingSampleId = dto.ManufacturingSampleId,
                 SedimentarySampleId = dto.SedimentarySampleId,
                 WorkerId = dto.WorkerId,
                 Notes = dto.Notes,
                 UserId = userId,
                 CreatedAt = DateTime.UtcNow
             });
             await Task.CompletedTask;
         });
        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-layering")]
        public async Task<IActionResult> CompleteLayering(int id, LayeringStepDto dto) =>
     await CompleteStepCoreAsync(
         id, LocationIds.VirtualLayering, "Layering",
         dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
         dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
         null, null, null, dto.Notes,
         async (order, userId) =>
         {
             _context.LayeringReports.Add(new LayeringReport
             {
                 ManufacturingOrderId = order.Id,
                 Temperature = dto.Temperature,
                 HumidityPercentage = dto.HumidityPercentage,
                 ImpurityWeight = dto.ImpurityWeight,
                 SedimentaryWeight = dto.SedimentaryWeight,
                 ProductWeight = dto.ProductWeight,
                 WorkerId = dto.WorkerId,
                 Notes = dto.Notes,
                 UserId = userId,
                 CreatedAt = DateTime.UtcNow
             });
             await Task.CompletedTask;
         });

        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-filtering")]
        public async Task<IActionResult> CompleteFiltering(int id, FilteringStepDto dto) =>
      await CompleteStepCoreAsync(
          id, LocationIds.VirtualFiltering, "Filtering",
          dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
          dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
          dto.ManufacturingSampleId, null, null, dto.Notes,
          async (order, userId) =>
          {
              _context.FilteringReports.Add(new FilteringReport
              {
                  ManufacturingOrderId = order.Id,
                  Temperature = dto.Temperature,
                  HumidityPercentage = dto.HumidityPercentage,
                  ImpurityWeight = dto.ImpurityWeight,
                  SedimentaryWeight = dto.SedimentaryWeight,
                  ProductWeight = dto.ProductWeight,
                  ManufacturingSampleId = dto.ManufacturingSampleId,
                  WorkerId = dto.WorkerId,
                  Notes = dto.Notes,
                  UserId = userId,
                  CreatedAt = DateTime.UtcNow
              });
              await Task.CompletedTask;
          });

        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-grinding")]
        public async Task<IActionResult> CompleteGrinding(int id, GrindingStepDto dto) =>
     await CompleteStepCoreAsync(
         id, LocationIds.VirtualGrinding, "Grinding",
         dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
         dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
         dto.ManufacturingSampleId, null, null, dto.Notes,
         async (order, userId) =>
         {
             _context.GrindingReports.Add(new GrindingReport
             {
                 ManufacturingOrderId = order.Id,
                 Temperature = dto.Temperature,
                 HumidityPercentage = dto.HumidityPercentage,
                 ImpurityWeight = dto.ImpurityWeight,
                 SedimentaryWeight = dto.SedimentaryWeight,
                 ProductWeight = dto.ProductWeight,
                 ManufacturingSampleId = dto.ManufacturingSampleId,
                 WorkerId = dto.WorkerId,
                 Notes = dto.Notes,
                 UserId = userId,
                 CreatedAt = DateTime.UtcNow
             });
             await Task.CompletedTask;
         });

        [Authorize(Roles = "Admin, Production, Manager")]
        [HttpPost("{id}/complete-compressing")]
        public async Task<IActionResult> CompleteCompressing(int id, CompressingStepDto dto) =>
     await CompleteStepCoreAsync(
         id, LocationIds.VirtualCompressing, "Compressing",
         dto.WorkerId, dto.Temperature, dto.HumidityPercentage,
         dto.ImpurityWeight, dto.SedimentaryWeight, dto.ProductWeight,
         dto.ManufacturingSampleId, null, dto.CompressionDuration, dto.Notes,
         async (order, userId) =>
         {
             _context.CompressingReports.Add(new CompressingReport
             {
                 ManufacturingOrderId = order.Id,
                 Temperature = dto.Temperature,
                 HumidityPercentage = dto.HumidityPercentage,
                 ImpurityWeight = dto.ImpurityWeight,
                 SedimentaryWeight = dto.SedimentaryWeight,
                 ProductWeight = dto.ProductWeight,
                 ManufacturingSampleId = dto.ManufacturingSampleId,
                 CompressionDuration = dto.CompressionDuration,
                 WorkerId = dto.WorkerId,
                 Notes = dto.Notes,
                 UserId = userId,
                 CreatedAt = DateTime.UtcNow
             });
             await Task.CompletedTask;
         });

        // ---------------------------------------------------------------
        // step completion core
        // ---------------------------------------------------------------

        private async Task<IActionResult> CompleteStepCoreAsync(
      int moId,
      int expectedVLocationId,
      string stepName,
      int workerId,
      decimal temperature,
      decimal humidityPercentage,
      decimal impurityWeight,
      decimal sedimentaryWeight,
      decimal productWeight,
      int? manufacturingSampleId,
      int? sedimentarySampleId,
      int? compressionDuration,
      string? notes,
      Func<ManufacturingOrder, string, Task> writeReportAsync)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.Id == moId);
            if (order is null) return NotFound(new { message = "Manufacturing order not found|أمر التصنيع غير موجود" });
            if (order.Status != ManufacturingOrderStatuses.InProgress)
                return Conflict(new { message = "Manufacturing order is not InProgress|أمر التصنيع ليس قيد التنفيذ" });
            if (order.ProtocolId is null)
                return BadRequest(new { message = "Manufacturing order has no protocol|أمر التصنيع لا يحتوي على بروتوكول" });

            if (!await _context.Workers.AnyAsync(w => w.Id == workerId && w.IsActive))
                return BadRequest(new { message = "Worker does not exist or is inactive|العامل غير موجود أو غير نشط" });

            var byproductError = ByproductMaterials.Validate(order.Product, impurityWeight, sedimentaryWeight);
            if (byproductError is not null)
                return BadRequest(new { message = byproductError });

            if (manufacturingSampleId.HasValue)
            {
                var s = await _context.Samples.FirstOrDefaultAsync(x => x.Id == manufacturingSampleId.Value);
                if (s is null) return BadRequest(new { message = "Manufacturing sample not found|عينة التصنيع غير موجودة" });
                if (s.SampleType != SampleTypes.Manufacturing)
                    return BadRequest(new { message = "Sample is not a manufacturing sample|العينة ليست عينة تصنيع" });
                if (s.ManufacturingOrderId != moId)
                    return BadRequest(new { message = "Manufacturing sample does not belong to this manufacturing order|عينة التصنيع لا تنتمي إلى أمر التصنيع هذا" });
            }

            if (sedimentarySampleId.HasValue)
            {
                var s = await _context.Samples.FirstOrDefaultAsync(x => x.Id == sedimentarySampleId.Value);
                if (s is null) return BadRequest(new { message = "Sedimentary sample not found|العينة الراسبية غير موجودة" });
                if (s.SampleType != SampleTypes.Sedimentary)
                    return BadRequest(new { message = "Sample is not a sedimentary sample|العينة ليست عينة راسبية" });
                if (s.ManufacturingOrderId != moId)
                    return BadRequest(new { message = "Sedimentary sample does not belong to this manufacturing order|العينة الراسبية لا تنتمي إلى أمر التصنيع هذا" });
            }

            // Load every source box of this MO (release order lines).
            var sourceUomIds = await _context.ReleaseOrders
    .Where(ro => ro.ManufacturingOrderId == moId && ro.TransferOrderId != null)
    .Join(_context.TransferOrders,
          ro => ro.TransferOrderId,
          t => t.Id,
          (ro, t) => t)
    .Where(t => t.FromLocationId == LocationIds.PreparingAccepted
             || t.FromLocationId == LocationIds.ByproductsAccepted)
    .Join(_context.TransferOrderLines,
          t => t.Id,
          l => l.TransferOrderId,
          (t, l) => l.UomId)
    .Distinct()
    .ToListAsync();

            if (sourceUomIds.Count == 0)
                return BadRequest(new { message = "No source boxes for this manufacturing order|لا توجد صناديق مصدر لأمر التصنيع هذا" });

            var boxes = await _context.UOMs
                .Where(u => sourceUomIds.Contains(u.Id))
                .ToListAsync();

            var notAtStep = boxes.Where(b => b.LocationId != expectedVLocationId).ToList();
            if (notAtStep.Count > 0)
                return Conflict(new
                {
                    message = $"Not all boxes are at the {stepName} step|ليست جميع الصناديق في خطوة {stepName}",
                    boxIdsNotAtStep = notAtStep.Select(b => b.Id).ToList()
                });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var nextLocationId = await _context.GetNextManufacturingDestinationAsync(
                    order.ProtocolId.Value, expectedVLocationId);

                var userId = CurrentUserId();
                var now = DateTime.UtcNow;

                foreach (var box in boxes)
                {
                    var fromLocationId = box.LocationId;
                    var fromShelfId = box.ShelfId;
                    box.LocationId = nextLocationId;
                    box.ShelfId = null;

                    _context.StockMoves.Add(new StockMove
                    {
                        UomId = box.Id,
                        FromLocationId = fromLocationId,
                        ToLocationId = nextLocationId,
                        FromShelfId = fromShelfId,
                        ToShelfId = null,
                        Quantity = box.Quantity,
                        MoveType = StockMoveTypes.Manual,
                        SourceType = StockMoveSources.ManufacturingStep,
                        SourceId = order.Id,
                        Reason = $"{stepName} completed",
                        MoveDate = now,
                        UserId = userId
                    });
                }

                await _context.SaveChangesAsync();

                await writeReportAsync(order, userId);

                await _context.SaveChangesAsync();

                var nextLocNames = await _context.Locations
                    .Where(l => l.Id == nextLocationId)
                    .Select(l => new { l.NameEn, l.NameAr })
                    .FirstOrDefaultAsync();

                await _notifications.MarkRelatedDoneAsync(
                    NotificationRelatedTypes.ManufacturingStepReady, order.Id);
                await _notifications.NotifyRolesAsync(
                    new[] { "Production" },
                    nextLocNames is not null
                        ? $"MO {order.Number} moved to {nextLocNames.NameEn}; ready for next step|أمر التصنيع {order.Number} انتقل إلى {nextLocNames.NameAr}؛ جاهز للخطوة التالية"
                        : $"MO {order.Number} completed {stepName}; ready for next step|أمر التصنيع {order.Number} أكمل خطوة {stepName}؛ جاهز للخطوة التالية",
                    NotificationRelatedTypes.ManufacturingStepReady,
                    relatedId: order.Id,
                    type: NotificationKinds.Action);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, $"Complete{stepName}Step",
                    $"Completed {stepName} for manufacturing order '{order.Number}' ({boxes.Count} box(es), OrderId: {order.Id})",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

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

        // ---------------------------------------------------------------
        // helpers
        // ---------------------------------------------------------------

        private async Task<Dictionary<int, decimal>> GetAvailableAsync(
            IEnumerable<int> materialIds, int locationId)
        {
            var ids = materialIds.Distinct().ToList();
            if (ids.Count == 0) return new();

            var boxQuantities = await _context.UOMs
                .Where(u => u.LocationId == locationId && u.MaterialId.HasValue && ids.Contains(u.MaterialId.Value))
                .GroupBy(u => u.MaterialId!.Value)
                .Select(g => new { MaterialId = g.Key, Total = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.MaterialId, x => x.Total);

            var boxIds = await _context.UOMs
                .Where(u => u.LocationId == locationId && u.MaterialId.HasValue && ids.Contains(u.MaterialId.Value))
                .Select(u => u.Id)
                .ToListAsync();

            if (boxIds.Count == 0) return boxQuantities;

            var reserved = await _context.TransferOrderLines
                .Where(l => boxIds.Contains(l.UomId) && l.TransferOrder.Status == TransferOrderStatuses.Done)
                .Join(_context.UOMs, l => l.UomId, u => u.Id, (l, u) => new { u.MaterialId, l.Quantity })
                .GroupBy(x => x.MaterialId!.Value)
                .Select(g => new { MaterialId = g.Key, Total = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.MaterialId, x => x.Total);

            foreach (var kv in reserved)
            {
                var current = boxQuantities.GetValueOrDefault(kv.Key, 0m);
                boxQuantities[kv.Key] = current - kv.Value;
            }

            return boxQuantities;
        }

        private async Task<ManufacturingOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.Product)
                .Include(o => o.FillingMaterial)
                .Include(o => o.MaterialLines).ThenInclude(l => l.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.FromLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.ToLocation)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Material)
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Uom).ThenInclude(u => u.Location).ThenInclude(loc => loc.Inventory)
                .Include(o => o.FillingReport).ThenInclude(r => r!.Lines)
                    .ThenInclude(l => l.ProductUom).ThenInclude(u => u!.Location)   // ← new include
                .FirstAsync(o => o.Id == id);
            return ToDto(order);
        }

        private static ManufacturingOrderResponseDto ToDto(ManufacturingOrder o)
        {
            var (statusAr, statusEn) = o.Status.GetBilingualNames();
            return new ManufacturingOrderResponseDto
            {
                Id = o.Id,
                Number = o.Number,
                OrderDate = o.OrderDate,
                DepartmentName = o.DepartmentName,

                ProductId = o.ProductId,
                ProductNumber = o.Product.ProductNumber,
                ProductNameEn = o.Product.NameEn,
                ProductNameAr = o.Product.NameAr,

                ProtocolId = o.ProtocolId,

                Lot = o.Lot,
                QuantityToManufacture = o.QuantityToManufacture,

                FillingMaterialId = o.FillingMaterialId,
                FillingMaterialNumber = o.FillingMaterial.MaterialNumber,
                FillingMaterialNameEn = o.FillingMaterial.NameEn,
                FillingMaterialNameAr = o.FillingMaterial.NameAr,
                FillingMaterialUnits = o.FillingMaterialUnits,

                Status = o.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,

                Notes = o.Notes,
                IsActive = o.IsActive,

                MaterialLines = o.MaterialLines
                    .OrderBy(l => l.Material.MaterialNumber)
                    .Select(l => new ManufacturingOrderMaterialLineResponseDto
                    {
                        Id = l.Id,
                        MaterialId = l.MaterialId,
                        MaterialNumber = l.Material.MaterialNumber,
                        MaterialNameEn = l.Material.NameEn,
                        MaterialNameAr = l.Material.NameAr,
                        Quantity = l.Quantity
                    }).ToList(),

                ReleaseOrders = o.ReleaseOrders
                    .OrderBy(r => r.Id)
                    .Select(r => new ReleaseOrderResponseDto
                    {
                        Id = r.Id,
                        Number = r.Number,
                        OrderDate = r.OrderDate,
                        ManufacturingOrderId = r.ManufacturingOrderId,
                        ManufacturingOrderNumber = o.Number,
                        Notes = r.Notes,
                        IsActive = r.IsActive,
                        TransferOrder = r.TransferOrder is null ? null : new TransferOrderResponseDto
                        {
                            Id = r.TransferOrder.Id,
                            FromLocationId = r.TransferOrder.FromLocationId,
                            FromLocationCode = r.TransferOrder.FromLocation?.Code ?? string.Empty,
                            ToLocationId = r.TransferOrder.ToLocationId,
                            ToLocationCode = r.TransferOrder.ToLocation?.Code ?? string.Empty,
                            MaterialId = r.TransferOrder.MaterialId,
                            MaterialNumber = r.TransferOrder.Material?.MaterialNumber ?? string.Empty,
                            MaterialNameEn = r.TransferOrder.Material?.NameEn ?? string.Empty,
                            MaterialNameAr = r.TransferOrder.Material?.NameAr ?? string.Empty,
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
                ProducedProducts = o.FillingReport?.Lines
    .Where(l => l.ProductUom != null)
    .Select(l => new ProducedProductDto
    {
        UomId = l.ProductUom!.Id,
        Barcode = l.ProductUom.Barcode,
        Number = l.ProductUom.Number,
        ProductId = o.ProductId,
        ProductNumber = o.Product.ProductNumber,
        ProductNameEn = o.Product.NameEn,
        ProductNameAr = o.Product.NameAr,
        Quantity = l.ProductUom.Quantity,
        Lot = l.ProductUom.Lot,
        LocationId = l.ProductUom.LocationId,
        LocationCode = l.ProductUom.Location?.Code ?? string.Empty
    }).ToList() ?? new List<ProducedProductDto>()

            };
        }
        private async Task<(decimal ProductWeight, decimal ImpurityWeight, decimal SedimentaryWeight)?>
      GetStepBeforeFillingTotalsAsync(ManufacturingOrder order)
        {
            if (order.ProtocolId is null) return null;

            var steps = await _context.ProtocolSteps
                .Where(ps => ps.ProtocolId == order.ProtocolId.Value)
                .OrderBy(ps => ps.OrderIndex)
                .Select(ps => new { ps.Step.VirtualLocationId })
                .ToListAsync();

            var fillingIdx = steps.FindIndex(s => s.VirtualLocationId == LocationIds.VirtualFilling);
            if (fillingIdx <= 0) return null;

            var prevVLocationId = steps[fillingIdx - 1].VirtualLocationId;
            if (prevVLocationId is null) return null;

            // Product weight: from the report of the step immediately before filling.
            decimal? productWeight = null;
            switch (prevVLocationId.Value)
            {
                case LocationIds.VirtualColdPress:
                    productWeight = await _context.ColdPressReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                case LocationIds.VirtualPress:
                    productWeight = await _context.PressReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                case LocationIds.VirtualLayering:
                    productWeight = await _context.LayeringReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                case LocationIds.VirtualFiltering:
                    productWeight = await _context.FilteringReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                case LocationIds.VirtualGrinding:
                    productWeight = await _context.GrindingReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                case LocationIds.VirtualCompressing:
                    productWeight = await _context.CompressingReports
                        .Where(x => x.ManufacturingOrderId == order.Id)
                        .Select(x => (decimal?)x.ProductWeight)
                        .FirstOrDefaultAsync();
                    break;
                default:
                    return null;
            }

            if (productWeight is null) return null;

            // Impurity and sedimentary: summed across all reports of all steps for this MO.
            var impuritySum =
                (await _context.ColdPressReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m) +
                (await _context.PressReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m) +
                (await _context.LayeringReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m) +
                (await _context.FilteringReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m) +
                (await _context.GrindingReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m) +
                (await _context.CompressingReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.ImpurityWeight) ?? 0m);

            var sedimentarySum =
                (await _context.ColdPressReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m) +
                (await _context.PressReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m) +
                (await _context.LayeringReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m) +
                (await _context.FilteringReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m) +
                (await _context.GrindingReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m) +
                (await _context.CompressingReports.Where(r => r.ManufacturingOrderId == order.Id).SumAsync(r => (decimal?)r.SedimentaryWeight) ?? 0m);

            return (productWeight.Value, impuritySum, sedimentarySum);
        }

        private async Task<long> AllocateUomNumberAsync(UOMKinds kind)
        {
            var max = await _context.UOMs
                .Where(u => u.Kind == kind)
                .Select(u => (long?)u.Number)
                .MaxAsync() ?? 0L;
            return max + 1;
        }

        private async Task<string> AllocateBarcodeAsync(UOMKinds kind)
        {
            var n = await AllocateUomNumberAsync(kind);
            return n.ToString("D8");
        }
        private string CurrentUserId() =>
    User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ?? "unknown";
    }
}
