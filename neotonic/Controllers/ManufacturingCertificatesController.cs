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
    [Route("api/manufacturingcertificates")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class ManufacturingCertificatesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public ManufacturingCertificatesController(AppDbContext context, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _notifications = notifications;
        }

        // ============================================================
        // FIELD CATALOGUE (seeded suggestions for the front)
        // ============================================================
        [HttpGet("field-catalogue")]
        public IActionResult Catalogue() =>
            Ok(ManufacturingCertificateCatalogue.All.Select(x => new
            {
                code = x.Code,
                nameEn = x.NameEn,
                nameAr = x.NameAr
            }));

        // ============================================================
        // CREATE
        // ============================================================
        [Authorize(Roles = "Admin, Lab, QA, Quality Manager")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateManufacturingCertificateDto dto)
        {
            var sample = await _context.Samples
                .FirstOrDefaultAsync(s => s.Id == dto.SampleId);
            if (sample is null || !sample.IsActive)
                return BadRequest(new { message = "Sample does not exist or is inactive|العينة غير موجود أو غير نشط" });
            if (sample.SampleType != SampleTypes.Manufacturing && sample.SampleType != SampleTypes.Sedimentary)
                return BadRequest(new { message = "Certificate requires a manufacturing or sedimentary sample|الشهادة تتطلب عينة تصنيع أو عينة راسبية" });
            if (sample.ManufacturingOrderId != dto.ManufacturingOrderId)
                return BadRequest(new { message = "Sample does not belong to the specified manufacturing order|العينة لا تنتمي إلى أمر التصنيع المحدد" });

            var order = await _context.ManufacturingOrders.FindAsync(dto.ManufacturingOrderId);
            if (order is null)
                return BadRequest(new { message = "Manufacturing order does not exist|أمر التصنيع غير موجود" });
            if (order.ProtocolId is null)
                return BadRequest(new { message = "Manufacturing order has no protocol|أمر التصنيع لا يحتوي على بروتوكول" });

            var step = await _context.Steps.FindAsync(dto.StepId);
            if (step is null)
                return BadRequest(new { message = "Step does not exist|الخطوة غير موجود" });

            var stepInProtocol = await _context.ProtocolSteps
                .AnyAsync(ps => ps.ProtocolId == order.ProtocolId.Value && ps.StepId == dto.StepId);
            if (!stepInProtocol)
                return BadRequest(new { message = "Step does not belong to the manufacturing order's protocol|الخطوة لا تنتمي إلى بروتوكول أمر التصنيع" });

            if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId && w.IsActive))
                return BadRequest(new { message = "Worker does not exist or is inactive|العامل غير موجود أو غير نشط" });

            var cert = new ManufacturingCertificate
            {
                ManufacturingOrderId = order.Id,
                SampleId = sample.Id,
                SampleType = sample.SampleType,
                StepId = step.Id,
                WorkerId = dto.WorkerId,
                Result = AnalysisResults.Pending,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CreatedAt = DateTime.UtcNow,
                Fields = dto.Fields.Select(f => new ManufacturingCertificateField
                {
                    NameEn = f.NameEn.Trim(),
                    NameAr = f.NameAr.Trim(),
                    Description = f.Description.Trim(),
                    Result = f.Result.Trim(),
                    Match = f.Match,
                    Unit = string.IsNullOrWhiteSpace(f.Unit) ? null : f.Unit.Trim(),
                    DisplayOrder = f.DisplayOrder
                }).ToList()
            };
            if (dto.Number.HasValue) cert.Number = dto.Number.Value;

            try
            {
                _context.ManufacturingCertificates.Add(cert);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A manufacturing certificate with this number already exists|شهادة تصنيع بهذا الرقم موجودة بالفعل" });
            }

            await _notifications.CloseSampleCertificateTasksAsync(sample.Id);
            await _notifications.NotifyAsync(
                "Admin",
                $"Manufacturing certificate {cert.Number} is pending a result|شهادة التصنيع {cert.Number} بانتظار تحديد النتيجة",
                NotificationRelatedTypes.ManufacturingCertificatePendingResult,
                relatedId: cert.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "CreateManufacturingCertificate",
                $"Created manufacturing certificate '{cert.Number}' for MO {order.Number}, sample {sample.Number}, step {step.StepNameEn} (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(cert.Id));
        }

        // ============================================================
        // UPDATE (fields are frozen once Result is set)
        // ============================================================
        [Authorize(Roles = "Admin, Lab, QA, Quality Manager")]
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateManufacturingCertificateDto dto)
        {
            var cert = await _context.ManufacturingCertificates
                .Include(c => c.Fields)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cert is null) return NotFound(new { message = "Manufacturing certificate not found|شهادة التصنيع غير موجود" });

            if (cert.Result != AnalysisResults.Pending)
                return Conflict(new { message = "Cannot edit the certificate after its result has been set|لا يمكن تعديل الشهادة بعد تحديد نتيجتها" });

            if (dto.WorkerId.HasValue)
            {
                if (!await _context.Workers.AnyAsync(w => w.Id == dto.WorkerId.Value && w.IsActive))
                    return BadRequest(new { message = "Worker does not exist or is inactive|العامل غير موجود أو غير نشط" });
                cert.WorkerId = dto.WorkerId.Value;
            }

            if (dto.Notes != null)
                cert.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            if (dto.Fields is not null)
            {
                _context.ManufacturingCertificateFields.RemoveRange(cert.Fields);
                _context.ManufacturingCertificateFields.AddRange(
                    dto.Fields.Select(f => new ManufacturingCertificateField
                    {
                        ManufacturingCertificateId = cert.Id,
                        NameEn = f.NameEn.Trim(),
                        NameAr = f.NameAr.Trim(),
                        Description = f.Description.Trim(),
                        Result = f.Result.Trim(),
                        Match = f.Match,
                        Unit = string.IsNullOrWhiteSpace(f.Unit) ? null : f.Unit.Trim(),
                        DisplayOrder = f.DisplayOrder
                    }));
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateManufacturingCertificate",
                $"Updated manufacturing certificate (Id: {cert.Id}, Number: {cert.Number})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(cert.Id));
        }

        // ============================================================
        // SET RESULT (Admin only — like the standard COA)
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPut("result/{id}")]
        public async Task<IActionResult> SetResult(int id, SetManufacturingCertificateResultDto dto)
        {
            var cert = await _context.ManufacturingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Manufacturing certificate not found|شهادة التصنيع غير موجود" });

            var result = dto.Result!.Value;
            var reason = string.IsNullOrWhiteSpace(dto.RejectionReason) ? null : dto.RejectionReason.Trim();

            if (result == AnalysisResults.Pending)
                return BadRequest(new { message = "Result must be Accepted or Rejected; Pending cannot be set via this endpoint|يجب أن تكون النتيجة مقبول أو مرفوض، لا يمكن تعيين قيد الانتظار عبر نقطة النهاية هذه" });
            if (result == AnalysisResults.Rejected && reason is null)
                return BadRequest(new { message = "Rejection reason is required when the result is Rejected|سبب الرفض مطلوب عندما تكون النتيجة مرفوض" });
            if (result != AnalysisResults.Rejected && reason is not null)
                return BadRequest(new { message = "Rejection reason is only allowed when the result is Rejected|سبب الرفض مسموح فقط عندما تكون النتيجة مرفوض" });

            cert.Result = result;
            cert.RejectionReason = reason;

            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.ManufacturingCertificatePendingResult, cert.Id);

            if (result == AnalysisResults.Rejected)
            {
                await _notifications.NotifyRolesAsync(
                    new[] { "Admin", "QA", "Quality Manager" },
                    $"Manufacturing certificate {cert.Number} rejected ({reason})|شهادة التصنيع {cert.Number} مرفوضة ({reason})",
                    NotificationRelatedTypes.ManufacturingCertificateRejected,
                    relatedId: cert.Id,
                    type: NotificationKinds.Info);
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "SetManufacturingCertificateResult",
                $"Set result {result} on manufacturing certificate '{cert.Number}' (Id: {cert.Id})" +
                (reason is null ? "" : $" reason: {reason}"),
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(cert.Id));
        }

        // ============================================================
        // READ
        // ============================================================
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? moId = null,
            [FromQuery] int? sampleId = null,
            [FromQuery] SampleTypes? sampleType = null,
            [FromQuery] int? stepId = null,
            [FromQuery] AnalysisResults? result = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = QueryWithIncludes();

            if (moId.HasValue) query = query.Where(c => c.ManufacturingOrderId == moId.Value);
            if (sampleId.HasValue) query = query.Where(c => c.SampleId == sampleId.Value);
            if (sampleType.HasValue) query = query.Where(c => c.SampleType == sampleType.Value);
            if (stepId.HasValue) query = query.Where(c => c.StepId == stepId.Value);
            if (result.HasValue) query = query.Where(c => c.Result == result.Value);

            var ordered = query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id);
            var total = await ordered.CountAsync();
            var certs = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new PagedResultDto<ManufacturingCertificateResponseDto>
            {
                Items = certs.Select(ToDto).ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.ManufacturingCertificates.AnyAsync(c => c.Id == id);
            if (!exists) return NotFound(new { message = "Manufacturing certificate not found|شهادة التصنيع غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        // Latest active certificate for a given sample — for the step-report UI.
        [HttpGet("by-sample/{sampleId}")]
        public async Task<IActionResult> BySample(int sampleId)
        {
            var cert = await QueryWithIncludes()
                .Where(c => c.SampleId == sampleId && c.IsActive)
                .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                .FirstOrDefaultAsync();
            if (cert is null) return Ok(null);
            return Ok(ToDto(cert));
        }

        // ============================================================
        // STATUS / DELETE
        // ============================================================
        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, DTOs.ChangeStatusDto dto)
        {
            var cert = await _context.ManufacturingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Manufacturing certificate not found|شهادة التصنيع غير موجود" });

            cert.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateManufacturingCertificate" : "DeactivateManufacturingCertificate",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} manufacturing certificate '{cert.Number}' (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Manufacturing certificate {(dto.IsActive ? "activated" : "deactivated")} successfully|شهادة التصنيع {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var cert = await _context.ManufacturingCertificates.FindAsync(id);
            if (cert is null) return NotFound(new { message = "Manufacturing certificate not found|شهادة التصنيع غير موجود" });

            _context.ManufacturingCertificates.Remove(cert);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                return Conflict(await _context.GetDeleteConflictsAsync(cert));
            }

            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.ManufacturingCertificatePendingResult, cert.Id);
            await _notifications.MarkRelatedDoneAsync(
                NotificationRelatedTypes.ManufacturingCertificateRejected, cert.Id);
            await _notifications.NotifySampleNeedsCertificateAsync(cert.SampleId);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "DeleteManufacturingCertificate",
                $"Deleted manufacturing certificate '{cert.Number}' (Id: {cert.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Manufacturing certificate deleted successfully|تم حذف شهادة التصنيع بنجاح" });
        }

        // ============================================================
        // HELPERS
        // ============================================================
        private IQueryable<ManufacturingCertificate> QueryWithIncludes() =>
            _context.ManufacturingCertificates
                .Include(c => c.ManufacturingOrder)
                .Include(c => c.Sample)
                .Include(c => c.Step)
                .Include(c => c.Worker)
                .Include(c => c.Fields);

        private async Task<ManufacturingCertificateResponseDto> ToResponseDto(int id)
        {
            var cert = await QueryWithIncludes().FirstAsync(c => c.Id == id);
            return ToDto(cert);
        }

        private static ManufacturingCertificateResponseDto ToDto(ManufacturingCertificate c)
        {
            var (resultAr, resultEn) = c.Result.GetBilingualNames();
            var (sampleTypeAr, sampleTypeEn) = c.SampleType.GetBilingualNames();
            return new ManufacturingCertificateResponseDto
            {
                Id = c.Id,
                Number = c.Number,
                CreatedAt = c.CreatedAt,
                ManufacturingOrderId = c.ManufacturingOrderId,
                ManufacturingOrderNumber = c.ManufacturingOrder.Number,
                SampleId = c.SampleId,
                SampleNumber = c.Sample.Number,
                SampleType = c.SampleType,
                SampleTypeNameEn = sampleTypeEn,
                SampleTypeNameAr = sampleTypeAr,
                StepId = c.StepId,
                StepNumber = c.Step.StepNumber,
                StepNameEn = c.Step.StepNameEn,
                StepNameAr = c.Step.StepNameAr,
                WorkerId = c.WorkerId,
                WorkerNumber = c.Worker.WorkerNumber,
                WorkerNameEn = c.Worker.NameEn,
                WorkerNameAr = c.Worker.NameAr,
                Result = c.Result,
                ResultNameEn = resultEn,
                ResultNameAr = resultAr,
                RejectionReason = c.RejectionReason,
                AllMatch = c.Fields.All(f => f.Match),
                Notes = c.Notes,
                IsActive = c.IsActive,
                Fields = c.Fields
                    .OrderBy(f => f.DisplayOrder).ThenBy(f => f.Id)
                    .Select(f => new ManufacturingCertificateFieldResponseDto
                    {
                        Id = f.Id,
                        NameEn = f.NameEn,
                        NameAr = f.NameAr,
                        Description = f.Description,
                        Result = f.Result,
                        Match = f.Match,
                        Unit = f.Unit,
                        DisplayOrder = f.DisplayOrder
                    }).ToList()
            };
        }
    }
}