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

        public ManufacturingOrdersController(AppDbContext context, IAuditLogService audit, ITransferOrderService transfer)
        {
            _context = context;
            _audit = audit;
            _transfer = transfer;
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateManufacturingOrderDto dto)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == dto.ProductId && p.IsActive);
            if (product is null)
                return BadRequest(new { message = "Product does not exist or is inactive" });

            var filling = await _context.Materials
                .Include(m => m.MaterialType)
                .FirstOrDefaultAsync(m => m.Id == dto.FillingMaterialId && m.IsActive);
            if (filling is null)
                return BadRequest(new { message = "Filling material does not exist or is inactive" });
            if (!filling.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                && !filling.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                return BadRequest(new { message = "Selected material is not of material type 'filling'" });

            var departmentName = dto.DepartmentName?.Trim();
            if (string.IsNullOrWhiteSpace(departmentName))
                return BadRequest(new { message = "Department name is required" });

            var materialIds = dto.MaterialLines.Select(l => l.MaterialId).ToList();
            if (materialIds.Distinct().Count() != materialIds.Count)
                return BadRequest(new { message = "The same material cannot appear twice in one order" });

            var validMaterials = await _context.Materials
                .Where(m => materialIds.Contains(m.Id) && m.IsActive)
                .Select(m => m.Id).ToListAsync();
            var invalidIds = materialIds.Except(validMaterials).ToList();
            if (invalidIds.Count > 0)
                return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(", ", invalidIds)}" });

            var i2Availability = await GetAvailableAsync(materialIds, LocationIds.PreparingAccepted);
            foreach (var line in dto.MaterialLines)
            {
                var available = i2Availability.GetValueOrDefault(line.MaterialId, 0m);
                if (line.Quantity > available)
                    return BadRequest(new { message = $"Material {line.MaterialId} has only {available} available in I2 Accepted (requested {line.Quantity})" });
            }

            var fillingAvailability = (await GetAvailableAsync(new[] { filling.Id }, LocationIds.FillingAccepted))
                .GetValueOrDefault(filling.Id, 0m);
            if (dto.FillingMaterialUnits > fillingAvailability)
                return BadRequest(new { message = $"Filling material has only {fillingAvailability} available in Filling Accepted (requested {dto.FillingMaterialUnits} units)" });

            var lotCode = string.IsNullOrWhiteSpace(product.LotCode) ? product.NameEn : product.LotCode!;
            if (string.IsNullOrWhiteSpace(lotCode))
                return BadRequest(new { message = "Product has no lot code and no English name to fall back on" });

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
                    var transfer = await _transfer.CreateAsync(
                        LocationIds.PreparingAccepted,
                        LocationIds.ProductionFloor,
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
                    LocationIds.ProductionFloor,
                    filling.Id,
                    dto.FillingMaterialUnits,
                    allowOffFlowDestination: true);

                _context.ReleaseOrders.Add(new ReleaseOrder
                {
                    ManufacturingOrderId = order.Id,
                    TransferOrderId = fillingTransfer.Id
                });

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
                return Conflict(new { message = "A manufacturing order with this number or lot already exists" });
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

        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateManufacturingOrderDto dto)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.MaterialLines)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found" });
            if (order.Status != ManufacturingOrderStatuses.New)
                return Conflict(new { message = "Only New manufacturing orders can be edited" });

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
                    return BadRequest(new { message = "Filling material does not exist or is inactive" });
                if (!filling.MaterialType.NameEn.Contains("filling", StringComparison.OrdinalIgnoreCase)
                    && !filling.MaterialType.NameAr.Contains("تعبئة", StringComparison.Ordinal))
                    return BadRequest(new { message = "Selected material is not of material type 'filling'" });
                order.FillingMaterialId = filling.Id;
            }

            if (dto.FillingMaterialUnits.HasValue)
            {
                var fillingAvailable = (await GetAvailableAsync(new[] { order.FillingMaterialId }, LocationIds.FillingAccepted))
                    .GetValueOrDefault(order.FillingMaterialId, 0m);
                if (dto.FillingMaterialUnits.Value > fillingAvailable)
                    return BadRequest(new { message = $"Filling material has only {fillingAvailable} available in Filling Accepted" });
                order.FillingMaterialUnits = dto.FillingMaterialUnits.Value;
            }

            if (dto.Notes != null)
                order.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.MaterialLines is not null)
            {
                var materialIds = dto.MaterialLines.Select(l => l.MaterialId).ToList();
                if (materialIds.Distinct().Count() != materialIds.Count)
                    return BadRequest(new { message = "The same material cannot appear twice in one order" });

                var validMaterials = await _context.Materials
                    .Where(m => materialIds.Contains(m.Id) && m.IsActive)
                    .Select(m => m.Id).ToListAsync();
                var invalidIds = materialIds.Except(validMaterials).ToList();
                if (invalidIds.Count > 0)
                    return BadRequest(new { message = $"Materials do not exist or are inactive: {string.Join(", ", invalidIds)}" });

                var availability = await GetAvailableAsync(materialIds, LocationIds.PreparingAccepted);
                foreach (var line in dto.MaterialLines)
                {
                    var available = availability.GetValueOrDefault(line.MaterialId, 0m);
                    if (line.Quantity > available)
                        return BadRequest(new { message = $"Material {line.MaterialId} has only {available} available in I2 Accepted" });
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
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom)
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
            if (!exists) return NotFound(new { message = "Manufacturing order not found" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.ManufacturingOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateManufacturingOrder" : "DeactivateManufacturingOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} manufacturing order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Manufacturing order {(dto.IsActive ? "activated" : "deactivated")} successfully" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.ManufacturingOrders
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Manufacturing order not found" });
            if (order.Status != ManufacturingOrderStatuses.New)
                return Conflict(new { message = "Only New manufacturing orders can be deleted" });

            if (order.ReleaseOrders.Any(r => r.TransferOrder is not null
                                             && r.TransferOrder.Status != TransferOrderStatuses.New))
                return Conflict(new { message = "Cannot delete: one or more release orders have already been Done or Executed" });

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
                await tx.CommitAsync();

                await _audit.LogAsync(User, "DeleteManufacturingOrder",
                    $"Deleted manufacturing order '{order.Number}' (Id: {order.Id}, {releaseOrderIds.Count} release order(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(new { message = "Manufacturing order deleted successfully" });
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
            if (material is null) return NotFound(new { message = "Material not found" });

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
            var material = await _context.Materials
                .FirstOrDefaultAsync(m => m.Id == materialId);
            if (material is null) return NotFound(new { message = "Material not found" });

            var available = (await GetAvailableAsync(new[] { materialId }, LocationIds.PreparingAccepted))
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
                .Include(o => o.ReleaseOrders).ThenInclude(r => r.TransferOrder!).ThenInclude(t => t.Lines).ThenInclude(l => l.Uom)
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
                                BoxQuantity = l.Uom?.Quantity ?? 0m,
                                LineQuantity = l.Quantity,
                                IsScanned = l.IsScanned,
                                ShelfId = l.Uom?.ShelfId
                            }).ToList()
                        }
                    }).ToList()
            };
        }
    }
}