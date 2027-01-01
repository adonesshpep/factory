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
    [Route("api/hr/resignation-requests")]
    [Authorize(Roles = "Admin,Manager")] // adjust to the roles that may see HR data
    public class ResignationRequestsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ResignationRequestsController(AppDbContext db) => _db = db;

        [HttpGet("statuses")]
        public IActionResult GetStatuses() => Ok(EnumExtensions.GetOptions<ResignationStatus>());

        // from/to filter the effective date
        [HttpGet]
        public async Task<ActionResult<List<ResignationRequestResponseDto>>> GetAll(
            [FromQuery] int? workerId, [FromQuery] int? departmentId, [FromQuery] ResignationStatus? status,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = FullQuery();

            if (workerId.HasValue) query = query.Where(r => r.WorkerId == workerId);
            if (departmentId.HasValue) query = query.Where(r => r.DepartmentId == departmentId);
            if (status.HasValue) query = query.Where(r => r.Status == status);
            if (from.HasValue) query = query.Where(r => r.EffectiveDate >= from);
            if (to.HasValue) query = query.Where(r => r.EffectiveDate <= to);

            var list = await query.OrderByDescending(r => r.EffectiveDate)
                .ThenByDescending(r => r.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ResignationRequestResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<ResignationRequestResponseDto>> Create(SaveResignationRequestDto dto)
        {
            var requestDate = dto.RequestDate ?? DateOnly.FromDateTime(DateTime.Today);

            var error = await Validate(dto, requestDate, null);
            if (error != null) return BadRequest(new { message = error });

            var entity = new ResignationRequest { Status = ResignationStatus.PendingHr };
            Apply(entity, dto, requestDate);

            _db.ResignationRequests.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDto(entity.Id));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ResignationRequestResponseDto>> Update(int id, SaveResignationRequestDto dto)
        {
            var entity = await _db.ResignationRequests.FindAsync(id);
            if (entity is null) return NotFound();

            if (!entity.IsActive || entity.Status != ResignationStatus.PendingHr)
                return BadRequest(new { message = "Only active requests still pending the HR manager can be edited." });

            var requestDate = dto.RequestDate ?? entity.RequestDate;

            var error = await Validate(dto, requestDate, id);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto, requestDate);
            await _db.SaveChangesAsync();

            return Ok(await LoadDto(id));
        }

        // Step 1: the HR manager approves or rejects
        [HttpPut("{id:int}/hr-decision")]
        public Task<ActionResult<ResignationRequestResponseDto>> HrDecision(int id, ResignationDecisionDto dto) =>
            Decide(id, dto, generalManagerStage: false);

        // Step 2: the general manager approves or rejects
        [HttpPut("{id:int}/general-manager-decision")]
        public Task<ActionResult<ResignationRequestResponseDto>> GeneralManagerDecision(int id, ResignationDecisionDto dto) =>
            Decide(id, dto, generalManagerStage: true);

        // Soft delete toggle (withdraws the request, or cancels an approved one)
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.ResignationRequests.FindAsync(id);
            if (entity is null) return NotFound();

            // re-activating must not create a second live resignation
            if (dto.IsActive && !entity.IsActive && entity.Status != ResignationStatus.Rejected &&
                await HasLiveRequest(entity.WorkerId, id))
            {
                return BadRequest(new { message = "This employee already has another live resignation request." });
            }

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (only while pending the HR manager, or rejected)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.ResignationRequests.FindAsync(id);
            if (entity is null) return NotFound();

            if (entity.Status is ResignationStatus.PendingGeneralManager or ResignationStatus.Approved)
                return BadRequest(new { message = "Requests that passed the HR manager cannot be deleted, deactivate it instead." });

            _db.ResignationRequests.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<ResignationRequest> FullQuery() =>
            _db.ResignationRequests.AsNoTracking()
                .Include(r => r.Worker)
                .Include(r => r.Department)
                .Include(r => r.HrManager)
                .Include(r => r.GeneralManager);

        private async Task<ActionResult<ResignationRequestResponseDto>> Decide(
            int id, ResignationDecisionDto dto, bool generalManagerStage)
        {
            var request = await _db.ResignationRequests.FindAsync(id);
            if (request is null) return NotFound();

            if (!request.IsActive)
                return BadRequest(new { message = "This request is deactivated." });

            var expected = generalManagerStage ? ResignationStatus.PendingGeneralManager : ResignationStatus.PendingHr;
            if (request.Status != expected)
            {
                return BadRequest(new
                {
                    message = generalManagerStage
                        ? "The request is not waiting for the general manager."
                        : "The request is not waiting for the HR manager."
                });
            }

            if (dto.DecidedById == request.WorkerId)
                return BadRequest(new { message = "The employee cannot decide on his own request." });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.DecidedById))
                return BadRequest(new { message = "Decision maker not found." });

            var today = DateOnly.FromDateTime(DateTime.Today);

            if (generalManagerStage)
            {
                request.GeneralManagerId = dto.DecidedById;
                request.GeneralManagerDecisionDate = today;
                request.Status = dto.Approve ? ResignationStatus.Approved : ResignationStatus.Rejected;
            }
            else
            {
                request.HrManagerId = dto.DecidedById;
                request.HrDecisionDate = today;
                request.Status = dto.Approve ? ResignationStatus.PendingGeneralManager : ResignationStatus.Rejected;
            }

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Another active, non-rejected request of the same employee
        private Task<bool> HasLiveRequest(int workerId, int excludeId) =>
            _db.ResignationRequests.AnyAsync(r =>
                r.Id != excludeId && r.WorkerId == workerId && r.IsActive &&
                r.Status != ResignationStatus.Rejected);

        private async Task<string?> Validate(SaveResignationRequestDto dto, DateOnly requestDate, int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(dto.JobTitle))
                return "JobTitle is required.";

            if (string.IsNullOrWhiteSpace(dto.Reason))
                return "Reason is required.";

            if (!dto.VoluntaryDeclaration)
                return "The employee must confirm that he resigns of his own free will.";

            if (dto.EffectiveDate < requestDate)
                return "EffectiveDate cannot be before the request date.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.WorkerId))
                return "Worker not found.";

            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                return "Department not found.";

            if (await HasLiveRequest(dto.WorkerId, excludeId ?? 0))
                return "This employee already has a live resignation request.";

            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Copies the fields from the DTO (status and decisions are not touched here)
        private static void Apply(ResignationRequest entity, SaveResignationRequestDto dto, DateOnly requestDate)
        {
            entity.WorkerId = dto.WorkerId;
            entity.FatherName = NormalizeText(dto.FatherName);
            entity.DepartmentId = dto.DepartmentId;
            entity.JobTitle = dto.JobTitle.Trim();
            entity.Reason = dto.Reason.Trim();
            entity.RequestDate = requestDate;
            entity.EffectiveDate = dto.EffectiveDate;
            entity.VoluntaryDeclaration = dto.VoluntaryDeclaration;
        }

        private async Task<ResignationRequestResponseDto?> LoadDto(int id)
        {
            var entity = await FullQuery().FirstOrDefaultAsync(r => r.Id == id);
            return entity is null ? null : ToDto(entity);
        }

        private static ResignationRequestResponseDto ToDto(ResignationRequest r)
        {
            var (statusAr, statusEn) = r.Status.GetBilingualNames();

            return new ResignationRequestResponseDto
            {
                Id = r.Id,
                WorkerId = r.WorkerId,
                WorkerNameEn = r.Worker.NameEn,
                WorkerNameAr = r.Worker.NameAr,
                FatherName = r.FatherName,
                DepartmentId = r.DepartmentId,
                DepartmentNameEn = r.Department.NameEn,
                DepartmentNameAr = r.Department.NameAr,
                JobTitle = r.JobTitle,
                Reason = r.Reason,
                RequestDate = r.RequestDate,
                EffectiveDate = r.EffectiveDate,
                VoluntaryDeclaration = r.VoluntaryDeclaration,
                Status = (int)r.Status,
                StatusNameAr = statusAr,
                StatusNameEn = statusEn,
                HrManagerId = r.HrManagerId,
                HrManagerNameEn = r.HrManager?.NameEn,
                HrManagerNameAr = r.HrManager?.NameAr,
                HrDecisionDate = r.HrDecisionDate,
                GeneralManagerId = r.GeneralManagerId,
                GeneralManagerNameEn = r.GeneralManager?.NameEn,
                GeneralManagerNameAr = r.GeneralManager?.NameAr,
                GeneralManagerDecisionDate = r.GeneralManagerDecisionDate,
                IsActive = r.IsActive
            };
        }
    }
}