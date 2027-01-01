using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.HR;
using neotonic.Helpers;
using neotonic.Models.HR;
// plus the usings for AppDbContext and your shared ChangeStatusDto

namespace neotonic.Controllers.HR
{
    [ApiController]
    [Route("api/hr/employee-warnings")]
    [Authorize(Roles = "Admin,Manager")] // adjust; consider a narrower role for the decision endpoint
    public class EmployeeWarningsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EmployeeWarningsController(AppDbContext db) => _db = db;

        // Pending / Approved / Rejected
        [HttpGet("statuses")]
        public IActionResult GetStatuses() => Ok(EnumExtensions.GetOptions<WarningStatus>());

        // Suggested number for the next warning of this employee
        [HttpGet("next-number/{workerId:int}")]
        public async Task<IActionResult> GetNextNumber(int workerId)
        {
            if (!await _db.Workers.AnyAsync(w => w.Id == workerId))
                return NotFound(new { message = "Worker not found." });

            var last = await CountedWarnings(workerId).MaxAsync(w => (int?)w.WarningNumber) ?? 0;
            return Ok(new { workerId, nextNumber = last + 1 });
        }

        [HttpGet]
        public async Task<ActionResult<List<EmployeeWarningResponseDto>>> GetAll(
            [FromQuery] int? workerId, [FromQuery] int? issuedById, [FromQuery] WarningStatus? status,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = FullQuery();

            if (workerId.HasValue) query = query.Where(w => w.WorkerId == workerId);
            if (issuedById.HasValue) query = query.Where(w => w.IssuedById == issuedById);
            if (status.HasValue) query = query.Where(w => w.Status == status);
            if (from.HasValue) query = query.Where(w => w.WarningDate >= from);
            if (to.HasValue) query = query.Where(w => w.WarningDate <= to);

            var list = await query.OrderByDescending(w => w.WarningDate)
                .ThenByDescending(w => w.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmployeeWarningResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<EmployeeWarningResponseDto>> Create(SaveEmployeeWarningDto dto)
        {
            var error = await Validate(dto, null);
            if (error != null) return BadRequest(new { message = error });

            var entity = new EmployeeWarning { Status = WarningStatus.Pending };
            Apply(entity, dto);

            _db.EmployeeWarnings.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDto(entity.Id));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<EmployeeWarningResponseDto>> Update(int id, SaveEmployeeWarningDto dto)
        {
            var entity = await _db.EmployeeWarnings.FindAsync(id);
            if (entity is null) return NotFound();

            if (entity.Status != WarningStatus.Pending)
                return BadRequest(new { message = "Only warnings pending approval can be edited." });

            var error = await Validate(dto, id);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto);
            await _db.SaveChangesAsync();

            return Ok(await LoadDto(id));
        }

        // The general manager approves or rejects a pending warning
        [HttpPut("{id:int}/decision")]
        public async Task<ActionResult<EmployeeWarningResponseDto>> Decide(int id, WarningDecisionDto dto)
        {
            var entity = await _db.EmployeeWarnings.FindAsync(id);
            if (entity is null) return NotFound();

            if (!entity.IsActive)
                return BadRequest(new { message = "This warning is deactivated." });

            if (entity.Status != WarningStatus.Pending)
                return BadRequest(new { message = "A decision was already taken on this warning." });

            if (dto.DecidedById == entity.WorkerId)
                return BadRequest(new { message = "The employee cannot decide on his own warning." });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.DecidedById))
                return BadRequest(new { message = "Decision maker not found." });

            entity.Status = dto.Approve ? WarningStatus.Approved : WarningStatus.Rejected;
            entity.DecidedById = dto.DecidedById;
            entity.DecisionDate = DateOnly.FromDateTime(DateTime.Today);

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Soft delete toggle (for an approved warning this cancels it)
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.EmployeeWarnings.FindAsync(id);
            if (entity is null) return NotFound();

            // re-activating must not duplicate a number that is in use again
            if (dto.IsActive && !entity.IsActive && entity.Status != WarningStatus.Rejected &&
                await CountedWarnings(entity.WorkerId)
                    .AnyAsync(w => w.Id != id && w.WarningNumber == entity.WarningNumber))
            {
                return BadRequest(new { message = "Another active warning of this employee already uses this number." });
            }

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (not for approved warnings, deactivate those instead)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.EmployeeWarnings.FindAsync(id);
            if (entity is null) return NotFound();

            if (entity.Status == WarningStatus.Approved)
                return BadRequest(new { message = "Approved warnings cannot be deleted, deactivate it instead." });

            _db.EmployeeWarnings.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<EmployeeWarning> FullQuery() =>
            _db.EmployeeWarnings.AsNoTracking()
                .Include(w => w.Worker)
                .Include(w => w.IssuedBy)
                .Include(w => w.DecidedBy);

        // Warnings that "use" a number: active and not rejected
        private IQueryable<EmployeeWarning> CountedWarnings(int workerId) =>
            _db.EmployeeWarnings.Where(w =>
                w.WorkerId == workerId && w.IsActive && w.Status != WarningStatus.Rejected);

        private async Task<string?> Validate(SaveEmployeeWarningDto dto, int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason))
                return "Reason is required.";

            if (dto.WorkerId == dto.IssuedById)
                return "The employee cannot issue a warning to himself.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.WorkerId))
                return "Worker not found.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.IssuedById))
                return "Issuer not found.";

            var exclude = excludeId ?? 0;
            if (await CountedWarnings(dto.WorkerId)
                    .AnyAsync(w => w.Id != exclude && w.WarningNumber == dto.WarningNumber))
                return $"This employee already has an active warning number {dto.WarningNumber}.";

            return null;
        }

        // Copies the fields from the DTO (status and decision are not touched here)
        private static void Apply(EmployeeWarning entity, SaveEmployeeWarningDto dto)
        {
            entity.WorkerId = dto.WorkerId;
            entity.IssuedById = dto.IssuedById;
            entity.WarningNumber = dto.WarningNumber;
            entity.WarningDate = dto.WarningDate
                ?? (entity.WarningDate == default ? DateOnly.FromDateTime(DateTime.Today) : entity.WarningDate);
            entity.Reason = dto.Reason.Trim();
        }

        private async Task<EmployeeWarningResponseDto?> LoadDto(int id)
        {
            var entity = await FullQuery().FirstOrDefaultAsync(w => w.Id == id);
            return entity is null ? null : ToDto(entity);
        }

        private static EmployeeWarningResponseDto ToDto(EmployeeWarning w)
        {
            var (statusAr, statusEn) = w.Status.GetBilingualNames();

            return new EmployeeWarningResponseDto
            {
                Id = w.Id,
                WorkerId = w.WorkerId,
                WorkerNameEn = w.Worker.NameEn,
                WorkerNameAr = w.Worker.NameAr,
                IssuedById = w.IssuedById,
                IssuedByNameEn = w.IssuedBy.NameEn,
                IssuedByNameAr = w.IssuedBy.NameAr,
                WarningNumber = w.WarningNumber,
                WarningDate = w.WarningDate,
                Reason = w.Reason,
                Status = (int)w.Status,
                StatusNameAr = statusAr,
                StatusNameEn = statusEn,
                DecidedById = w.DecidedById,
                DecidedByNameEn = w.DecidedBy?.NameEn,
                DecidedByNameAr = w.DecidedBy?.NameAr,
                DecisionDate = w.DecisionDate,
                IsActive = w.IsActive
            };
        }
    }
}