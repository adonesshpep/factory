using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    [Route("api/products")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;
        public ProductsController(AppDbContext context, IAuditLogService auditLogService)
        {
            _context = context;
            _auditLogService = auditLogService;
        }
        [Authorize(Roles = "Admin, Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateProductDto dto)
        {
            // 1. Basic name validation
            var nameEn = dto.NameEn?.Trim();
            var nameAr = dto.NameAr?.Trim();
            if (!BilingualFieldResolver.TryResolve(nameEn, nameAr, out var resolvedEn, out var resolvedAr))
                return BadRequest(new { message = "At least one of English Name or Arabic Name must be provided|يجب توفير الاسم بالإنجليزية أو بالعربية على الأقل" });

            // 2. Category check
            var category = await _context.Categories.FindAsync(dto.CategoryId);
            if (category is null || !category.IsActive)
                return BadRequest(new { message = "Category does not exist or is inactive|الفئة غير موجود أو غير نشط" });

            // 3. Kind-based forbidden-field checks — before any entity lookups,
            //    so a Sellable with ProtocolId fails fast without wasting DB queries.
            if (dto.Kind == ProductKinds.Sellable)
            {
                if (dto.Weight is null || dto.Weight <= 0)
                    return BadRequest(new { message = "Weight is required and must be greater than zero for sellable products|الوزن مطلوب ويجب أن يكون أكبر من صفر للمنتجات القابلة للبيع" });
                if (dto.SourceProductId is null)
                    return BadRequest(new { message = "Source product is required for sellable products|المنتج المصدر مطلوب للمنتجات القابلة للبيع" });
                if (dto.ProtocolId.HasValue)
                    return BadRequest(new { message = "Protocol is only valid for storage products|البروتوكول صالح فقط لمنتجات التخزين" });
                if (dto.ImpurityMaterialId.HasValue)
                    return BadRequest(new { message = "Impurity material is only valid for storage products|مادة الشوائب صالحة فقط لمنتجات التخزين" });
                if (dto.SedimentaryMaterialId.HasValue)
                    return BadRequest(new { message = "Sedimentary material is only valid for storage products|مادة الرواسب صالحة فقط لمنتجات التخزين" });
                if (!string.IsNullOrWhiteSpace(dto.LotCode))
                    return BadRequest(new { message = "Lot code is only valid for storage products|رمز التشغيلة صالح فقط لمنتجات التخزين" });
            }
            else // Storage
            {
                if (dto.Weight is not null)
                    return BadRequest(new { message = "Weight is only valid for sellable products|الوزن صالح فقط للمنتجات القابلة للبيع" });
                if (dto.SourceProductId is not null)
                    return BadRequest(new { message = "Source product is only valid for sellable products|المنتج المصدر صالح فقط للمنتجات القابلة للبيع" });
            }

            // 4. Referenced-entity existence checks — only for fields the kind allows
            if (dto.ProtocolId.HasValue)
            {
                var protocol = await _context.Protocols
                    .Include(p => p.StepType)
                    .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId.Value);
                if (protocol is null || !protocol.IsActive)
                    return BadRequest(new { message = "Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط" });
                if (!ManufacturingStepType.Matches(protocol.StepType))
                    return BadRequest(new { message = "Protocol is not a manufacturing protocol|البروتوكول ليس بروتوكول تصنيع" });
            }
            if (dto.ImpurityMaterialId.HasValue)
            {
                var impurity = await _context.Materials
                    .FirstOrDefaultAsync(m => m.Id == dto.ImpurityMaterialId.Value && m.IsActive);
                if (impurity is null)
                    return BadRequest(new { message = "Impurity material does not exist or is inactive|مادة الشوائب غير موجودة أو غير نشطة" });
            }
            if (dto.SedimentaryMaterialId.HasValue)
            {
                var sedimentary = await _context.Materials
                    .FirstOrDefaultAsync(m => m.Id == dto.SedimentaryMaterialId.Value && m.IsActive);
                if (sedimentary is null)
                    return BadRequest(new { message = "Sedimentary material does not exist or is inactive|مادة الرواسب غير موجودة أو غير نشطة" });
            }
            if (dto.SourceProductId.HasValue)
            {
                var source = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == dto.SourceProductId.Value && p.IsActive);
                if (source is null)
                    return BadRequest(new { message = "Source product does not exist or is inactive|المنتج المصدر غير موجود أو غير نشط" });
                if (source.Kind != ProductKinds.Storage)
                    return BadRequest(new { message = "Source product must be a Storage product|يجب أن يكون المنتج المصدر منتج تخزين" });
            }

            // 5. Build product
            var product = new Product
            {
                NameEn = resolvedEn,
                NameAr = resolvedAr,
                ProductNumber = dto.ProductNumber.Trim(),
                AccountingCode = dto.AccountingCode.Trim(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CategoryId = category.Id,
                IsSerialized = dto.IsSerialized,
                Kind = dto.Kind,
                ProtocolId = dto.Kind == ProductKinds.Storage ? dto.ProtocolId : null,
                LotCode = dto.Kind == ProductKinds.Storage && !string.IsNullOrWhiteSpace(dto.LotCode)
                    ? dto.LotCode.Trim()
                    : null,
                ImpurityMaterialId = dto.Kind == ProductKinds.Storage ? dto.ImpurityMaterialId : null,
                SedimentaryMaterialId = dto.Kind == ProductKinds.Storage ? dto.SedimentaryMaterialId : null,
                Weight = dto.Kind == ProductKinds.Sellable ? dto.Weight : null,
                SourceProductId = dto.Kind == ProductKinds.Sellable ? dto.SourceProductId : null
            };

            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                var field =
                    sqlEx.Message.Contains("ix_products_product_number") ? "product number" :
                    sqlEx.Message.Contains("ix_products_accounting_code") ? "accounting code" :
                    sqlEx.Message.Contains("ix_products_name_en") ? "English name" :
                    sqlEx.Message.Contains("ix_products_name_ar") ? "Arabic name" :
                    "value";

                return Conflict(new { message = $"A product with this {field} already exists|المنتج بهذا هذا الحقل موجود بالفعل" });
            }

            await _auditLogService.LogAsync(
                User,
                "CreateProduct",
                $"Created product '{product.NameEn}' / '{product.NameAr}' (Id: {product.Id}, Number: {product.ProductNumber})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(product));
        }

        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateProductDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null)
                return NotFound(new { message = "Product not found|المنتج غير موجود" });

            // 1. Kind is immutable — reject any attempt to change it
            if (dto.Kind.HasValue && dto.Kind.Value != product.Kind)
                return BadRequest(new { message = "Product kind cannot be changed. Delete and recreate if needed.|لا يمكن تغيير نوع المنتج. احذفه وأعد إنشاءه إذا لزم الأمر." });

            // 2. Kind-based forbidden-field checks — before any mutation
            if (product.Kind == ProductKinds.Sellable)
            {
                if (dto.ProtocolId.HasValue)
                    return BadRequest(new { message = "Protocol is only valid for storage products|البروتوكول صالح فقط لمنتجات التخزين" });
                if (dto.ImpurityMaterialId.HasValue)
                    return BadRequest(new { message = "Impurity material is only valid for storage products|مادة الشوائب صالحة فقط لمنتجات التخزين" });
                if (dto.SedimentaryMaterialId.HasValue)
                    return BadRequest(new { message = "Sedimentary material is only valid for storage products|مادة الرواسب صالحة فقط لمنتجات التخزين" });
                if (!string.IsNullOrWhiteSpace(dto.LotCode))
                    return BadRequest(new { message = "Lot code is only valid for storage products|رمز التشغيلة صالح فقط لمنتجات التخزين" });
            }
            else // Storage
            {
                if (dto.Weight.HasValue)
                    return BadRequest(new { message = "Weight is only valid for sellable products|الوزن صالح فقط للمنتجات القابلة للبيع" });
                if (dto.SourceProductId.HasValue)
                    return BadRequest(new { message = "Source product is only valid for sellable products|المنتج المصدر صالح فقط للمنتجات القابلة للبيع" });
            }

            // 3. Referenced-entity existence checks — before any mutation
            if (dto.CategoryId.HasValue)
            {
                var category = await _context.Categories.FindAsync(dto.CategoryId.Value);
                if (category is null || !category.IsActive)
                    return BadRequest(new { message = "Category does not exist or is inactive|الفئة غير موجود أو غير نشط" });
            }

            if (dto.ProtocolId.HasValue)
            {
                var protocol = await _context.Protocols
                    .Include(p => p.StepType)
                    .FirstOrDefaultAsync(p => p.Id == dto.ProtocolId.Value);
                if (protocol is null || !protocol.IsActive)
                    return BadRequest(new { message = "Protocol does not exist or is inactive|البروتوكول غير موجود أو غير نشط" });
                if (!ManufacturingStepType.Matches(protocol.StepType))
                    return BadRequest(new { message = "Protocol is not a manufacturing protocol|البروتوكول ليس بروتوكول تصنيع" });
            }

            if (dto.ImpurityMaterialId.HasValue)
            {
                var impurity = await _context.Materials
                    .FirstOrDefaultAsync(m => m.Id == dto.ImpurityMaterialId.Value && m.IsActive);
                if (impurity is null)
                    return BadRequest(new { message = "Impurity material does not exist or is inactive|مادة الشوائب غير موجودة أو غير نشطة" });
            }

            if (dto.SedimentaryMaterialId.HasValue)
            {
                var sedimentary = await _context.Materials
                    .FirstOrDefaultAsync(m => m.Id == dto.SedimentaryMaterialId.Value && m.IsActive);
                if (sedimentary is null)
                    return BadRequest(new { message = "Sedimentary material does not exist or is inactive|مادة الرواسب غير موجودة أو غير نشطة" });
            }

            if (dto.Weight.HasValue && dto.Weight.Value <= 0)
                return BadRequest(new { message = "Weight must be greater than zero|يجب أن يكون الوزن أكبر من صفر" });

            if (dto.SourceProductId.HasValue)
            {
                var source = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == dto.SourceProductId.Value && p.IsActive);
                if (source is null)
                    return BadRequest(new { message = "Source product does not exist or is inactive|المنتج المصدر غير موجود أو غير نشط" });
                if (source.Kind != ProductKinds.Storage)
                    return BadRequest(new { message = "Source product must be a Storage product|يجب أن يكون المنتج المصدر منتج تخزين" });
                if (source.Id == product.Id)
                    return BadRequest(new { message = "Source product cannot be the product itself|لا يمكن أن يكون المنتج المصدر هو المنتج نفسه" });
            }

            // 4. All validations passed — apply mutations
            var nameEn = string.IsNullOrWhiteSpace(dto.NameEn) ? null : dto.NameEn.Trim();
            var nameAr = string.IsNullOrWhiteSpace(dto.NameAr) ? null : dto.NameAr.Trim();
            if (nameEn != null || nameAr != null)
            {
                product.NameEn = nameEn ?? product.NameEn;
                product.NameAr = nameAr ?? product.NameAr;
            }

            if (!string.IsNullOrWhiteSpace(dto.ProductNumber))
                product.ProductNumber = dto.ProductNumber.Trim();
            if (!string.IsNullOrWhiteSpace(dto.AccountingCode))
                product.AccountingCode = dto.AccountingCode.Trim();

            if (dto.Notes != null)
                product.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.CategoryId.HasValue)
                product.CategoryId = dto.CategoryId.Value;

            // LotCode: null/empty/whitespace clears it
            if (dto.LotCode != null)
                product.LotCode = string.IsNullOrWhiteSpace(dto.LotCode) ? null : dto.LotCode.Trim();

            if (dto.ProtocolId.HasValue)
                product.ProtocolId = dto.ProtocolId.Value;
            if (dto.ImpurityMaterialId.HasValue)
                product.ImpurityMaterialId = dto.ImpurityMaterialId.Value;
            if (dto.SedimentaryMaterialId.HasValue)
                product.SedimentaryMaterialId = dto.SedimentaryMaterialId.Value;

            if (dto.Weight.HasValue)
                product.Weight = dto.Weight.Value;
            if (dto.SourceProductId.HasValue)
                product.SourceProductId = dto.SourceProductId.Value;

            if (dto.IsSerialized.HasValue)
                product.IsSerialized = dto.IsSerialized.Value;

            // 5. Save
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                var field =
                    sqlEx.Message.Contains("ix_products_product_number") ? "product number" :
                    sqlEx.Message.Contains("ix_products_accounting_code") ? "accounting code" :
                    sqlEx.Message.Contains("ix_products_name_en") ? "English name" :
                    sqlEx.Message.Contains("ix_products_name_ar") ? "Arabic name" :
                    "value";

                return Conflict(new { message = $"A product with this {field} already exists|المنتج بهذا هذا الحقل موجود بالفعل" });
            }

            await _auditLogService.LogAsync(
                User,
                "UpdateProduct",
                $"Updated product (Id: {product.Id}, Number: {product.ProductNumber})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(product));
        }
        [HttpGet("index")]
        public async Task<IActionResult> Index(
     [FromQuery] int page = 1,
     [FromQuery] int pageSize = 20,
     [FromQuery] ProductKinds? kind = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.Products
                .Include(m => m.Category)
                .Include(m => m.Protocol)
                .Include(m => m.ImpurityMaterial)
                .Include(m => m.SedimentaryMaterial)
                .Include(m => m.SourceProduct)
                .AsQueryable();

            if (kind.HasValue)
                query = query.Where(m => m.Kind == kind.Value);

            var ordered = query.OrderBy(m => m.Id);
            var totalCount = await ordered.CountAsync();

            var products = await ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new ProductResponseDto
                {
                    Id = m.Id,
                    NameEn = m.NameEn,
                    NameAr = m.NameAr,
                    ProductNumber = m.ProductNumber,
                    AccountingCode = m.AccountingCode,
                    Notes = m.Notes,

                    CategoryId = m.CategoryId,
                    CategoryNameEn = m.Category.NameEn,
                    CategoryNameAr = m.Category.NameAr,

                    ProtocolId = m.ProtocolId,
                    ProtocolNumber = m.Protocol != null ? m.Protocol.ProtocolNumber : null,
                    ProtocolNameEn = m.Protocol != null ? m.Protocol.NameEn : null,
                    ProtocolNameAr = m.Protocol != null ? m.Protocol.NameAr : null,

                    LotCode = m.LotCode,

                    ImpurityMaterialId = m.ImpurityMaterialId,
                    ImpurityMaterialNumber = m.ImpurityMaterial != null ? m.ImpurityMaterial.MaterialNumber : null,
                    ImpurityMaterialNameEn = m.ImpurityMaterial != null ? m.ImpurityMaterial.NameEn : null,
                    ImpurityMaterialNameAr = m.ImpurityMaterial != null ? m.ImpurityMaterial.NameAr : null,

                    SedimentaryMaterialId = m.SedimentaryMaterialId,
                    SedimentaryMaterialNumber = m.SedimentaryMaterial != null ? m.SedimentaryMaterial.MaterialNumber : null,
                    SedimentaryMaterialNameEn = m.SedimentaryMaterial != null ? m.SedimentaryMaterial.NameEn : null,
                    SedimentaryMaterialNameAr = m.SedimentaryMaterial != null ? m.SedimentaryMaterial.NameAr : null,

                    Kind = m.Kind,
                    KindNameEn = m.Kind == ProductKinds.Storage ? "Storage" : "Sellable",
                    KindNameAr = m.Kind == ProductKinds.Storage ? "مخزن" : "قابل للبيع",
                    Weight = m.Weight,
                    SourceProductId = m.SourceProductId,
                    SourceProductNumber = m.SourceProduct != null ? m.SourceProduct.ProductNumber : null,
                    SourceProductNameEn = m.SourceProduct != null ? m.SourceProduct.NameEn : null,
                    SourceProductNameAr = m.SourceProduct != null ? m.SourceProduct.NameAr : null,

                    IsSerialized = m.IsSerialized,
                    IsActive = m.IsActive
                })
                .ToListAsync();

            return Ok(new PagedResultDto<ProductResponseDto>
            {
                Items = products,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }
        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null)
            {
                return NotFound(new { message = "Product not found|المنتج غير موجود" });
            }

            _context.Products.Remove(product);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(product);
                return Conflict(conflictPayload);
            }

            await _auditLogService.LogAsync(
                User,
                "DeleteProduct",
                $"Deleted product '{product.NameEn}' / '{product.NameAr}' (Id: {product.Id}, Number: {product.ProductNumber})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Product deleted successfully|تم حذف المنتج بنجاح" });
        }
        [Authorize(Roles = "Admin, Manager")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null)
            {
                return NotFound(new { message = "Product not found|المنتج غير موجود" });
            }

            product.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                User,
                dto.IsActive ? "ActivateProduct" : "DeactivateProduct",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} product '{product.NameEn}' / '{product.NameAr}' (Id: {product.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Product {(dto.IsActive ? "activated" : "deactivated")} successfully|المنتج {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }
        private async Task<ProductResponseDto> ToResponseDto(Product product)
        {
            await _context.Entry(product).Reference(m => m.Category).LoadAsync();
            await _context.Entry(product).Reference(m => m.Protocol).LoadAsync();
            await _context.Entry(product).Reference(m => m.ImpurityMaterial).LoadAsync();
            await _context.Entry(product).Reference(m => m.SedimentaryMaterial).LoadAsync();
            await _context.Entry(product).Reference(m => m.SourceProduct).LoadAsync();

            return new ProductResponseDto
            {
                Id = product.Id,
                NameEn = product.NameEn,
                NameAr = product.NameAr,
                ProductNumber = product.ProductNumber,
                AccountingCode = product.AccountingCode,
                Notes = product.Notes,
                Kind = product.Kind,
                KindNameEn = product.Kind == ProductKinds.Storage ? "Storage" : "Sellable",
                KindNameAr = product.Kind == ProductKinds.Storage ? "مخزن" : "قابل للبيع",
                Weight = product.Weight,
                SourceProductId = product.SourceProductId,
                SourceProductNumber = product.SourceProduct?.ProductNumber,
                SourceProductNameEn = product.SourceProduct?.NameEn,
                SourceProductNameAr = product.SourceProduct?.NameAr,
                CategoryId = product.CategoryId,
                CategoryNameEn = product.Category.NameEn,
                CategoryNameAr = product.Category.NameAr,
                IsSerialized = product.IsSerialized,
                LotCode = product.LotCode,
                IsActive = product.IsActive,
                ProtocolId = product.ProtocolId,
                ProtocolNumber = product.Protocol?.ProtocolNumber,
                ProtocolNameEn = product.Protocol?.NameEn,
                ProtocolNameAr = product.Protocol?.NameAr,
                ImpurityMaterialId = product.ImpurityMaterialId,
                ImpurityMaterialNumber = product.ImpurityMaterial?.MaterialNumber,
                ImpurityMaterialNameEn = product.ImpurityMaterial?.NameEn,
                ImpurityMaterialNameAr = product.ImpurityMaterial?.NameAr,
                SedimentaryMaterialId = product.SedimentaryMaterialId,
                SedimentaryMaterialNumber = product.SedimentaryMaterial?.MaterialNumber,
                SedimentaryMaterialNameEn = product.SedimentaryMaterial?.NameEn,
                SedimentaryMaterialNameAr = product.SedimentaryMaterial?.NameAr,
            };
        }
    }
}