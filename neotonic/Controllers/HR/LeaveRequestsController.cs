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
    [Route("api/hr/leave-requests")]
    [Authorize(Roles = "Admin,Manager")] // adjust to the roles that may see HR data
    public class LeaveRequestsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public LeaveRequestsController(AppDbContext db) => _db = db;

        [HttpGet("statuses")]
        public IActionResult GetStatuses() => Ok(EnumExtensions.GetOptions<LeaveRequestStatus>());

        // from/to: requests whose leave overlaps this period
        [HttpGet]
        public async Task<ActionResult<List<LeaveRequestResponseDto>>> GetAll(
            [FromQuery] int? workerId, [FromQuery] int? departmentId, [FromQuery] LeaveRequestStatus? status,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = FullQuery();

            if (workerId.HasValue) query = query.Where(r => r.WorkerId == workerId);
            if (departmentId.HasValue) query = query.Where(r => r.DepartmentId == departmentId);
            if (status.HasValue) query = query.Where(r => r.Status == status);
            if (from.HasValue) query = query.Where(r => r.EndDate >= from);
            if (to.HasValue) query = query.Where(r => r.StartDate <= to);

            var list = await query.OrderByDescending(r => r.StartDate)
                .ThenByDescending(r => r.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<LeaveRequestResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<LeaveRequestResponseDto>> Create(SaveLeaveRequestDto dto)
        {
            var error = await Validate(dto, null);
            if (error != null) return BadRequest(new { message = error });

            var entity = new LeaveRequest { Status = LeaveRequestStatus.Pending };
            Apply(entity, dto);

            _db.LeaveRequests.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDto(entity.Id));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<LeaveRequestResponseDto>> Update(int id, SaveLeaveRequestDto dto)
        {
            var entity = await _db.LeaveRequests.FindAsync(id);
            if (entity is null) return NotFound();

            if (!entity.IsActive || entity.Status != LeaveRequestStatus.Pending)
                return BadRequest(new { message = "Only active requests still pending the department manager can be edited." });

            var error = await Validate(dto, id);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto);
            await _db.SaveChangesAsync();

            return Ok(await LoadDto(id));
        }

        // Step 1: the department manager approves or rejects
        [HttpPut("{id:int}/manager-decision")]
        public Task<ActionResult<LeaveRequestResponseDto>> ManagerDecision(int id, LeaveDecisionDto dto) =>
            Decide(id, dto, hrStage: false);

        // Step 2: the HR manager approves or rejects
        [HttpPut("{id:int}/hr-decision")]
        public Task<ActionResult<LeaveRequestResponseDto>> HrDecision(int id, LeaveDecisionDto dto) =>
            Decide(id, dto, hrStage: true);

        // Soft delete toggle (for an approved request this cancels it)
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.LeaveRequests.FindAsync(id);
            if (entity is null) return NotFound();

            // re-activating must not create an overlap
            if (dto.IsActive && !entity.IsActive && entity.Status != LeaveRequestStatus.Rejected &&
                await HasOverlap(entity.WorkerId, entity.StartDate, entity.EndDate, id))
            {
                return BadRequest(new { message = "This leave overlaps with another request of the same employee." });
            }

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (only while pending or rejected)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.LeaveRequests.FindAsync(id);
            if (entity is null) return NotFound();

            if (entity.Status is LeaveRequestStatus.ManagerApproved or LeaveRequestStatus.Approved)
                return BadRequest(new { message = "Requests that were approved cannot be deleted, deactivate it instead." });

            _db.LeaveRequests.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<LeaveRequest> FullQuery() =>
            _db.LeaveRequests.AsNoTracking()
                .Include(r => r.Worker)
                .Include(r => r.Department)
                .Include(r => r.Manager)
                .Include(r => r.HrManager);

        private async Task<ActionResult<LeaveRequestResponseDto>> Decide(int id, LeaveDecisionDto dto, bool hrStage)
        {
            var request = await _db.LeaveRequests.FindAsync(id);
            if (request is null) return NotFound();

            if (!request.IsActive)
                return BadRequest(new { message = "This request is deactivated." });

            var expected = hrStage ? LeaveRequestStatus.ManagerApproved : LeaveRequestStatus.Pending;
            if (request.Status != expected)
            {
                return BadRequest(new
                {
                    message = hrStage
                        ? "The request is not waiting for the HR manager."
                        : "The request is not waiting for the department manager."
                });
            }

            if (dto.DecidedById == request.WorkerId)
                return BadRequest(new { message = "The employee cannot decide on his own request." });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.DecidedById))
                return BadRequest(new { message = "Decision maker not found." });

            var today = DateOnly.FromDateTime(DateTime.Today);

            if (hrStage)
            {
                request.HrManagerId = dto.DecidedById;
                request.HrDecisionDate = today;
                request.Status = dto.Approve ? LeaveRequestStatus.Approved : LeaveRequestStatus.Rejected;
            }
            else
            {
                request.ManagerId = dto.DecidedById;
                request.ManagerDecisionDate = today;
                request.Status = dto.Approve ? LeaveRequestStatus.ManagerApproved : LeaveRequestStatus.Rejected;
            }

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Another active, non-rejected request of the worker that touches these dates
        private Task<bool> HasOverlap(int workerId, DateOnly start, DateOnly end, int excludeId) =>
            _db.LeaveRequests.AnyAsync(r =>
                r.Id != excludeId && r.WorkerId == workerId && r.IsActive &&
                r.Status != LeaveRequestStatus.Rejected &&
                r.StartDate <= end && r.EndDate >= start);

        private async Task<string?> Validate(SaveLeaveRequestDto dto, int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(dto.JobTitle))
                return "JobTitle is required.";

            if (string.IsNullOrWhiteSpace(dto.Reason))
                return "Reason is required.";

            if (dto.EndDate < dto.StartDate)
                return "EndDate cannot be before StartDate.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.WorkerId))
                return "Worker not found.";

            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                return "Department not found.";

            if (await HasOverlap(dto.WorkerId, dto.StartDate, dto.EndDate, excludeId ?? 0))
                return "This leave overlaps with another request of the same employee.";

            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Copies the fields from the DTO (status and decisions are not touched here)
        private static void Apply(LeaveRequest entity, SaveLeaveRequestDto dto)
        {
            entity.WorkerId = dto.WorkerId;
            entity.RequestDate = dto.RequestDate
                ?? (entity.RequestDate == default ? DateOnly.FromDateTime(DateTime.Today) : entity.RequestDate);
            entity.DepartmentId = dto.DepartmentId;
            entity.WorkPlace = NormalizeText(dto.WorkPlace);
            entity.JobTitle = dto.JobTitle.Trim();
            entity.StartDate = dto.StartDate;
            entity.EndDate = dto.EndDate;
            entity.Reason = dto.Reason.Trim();
        }

        private async Task<LeaveRequestResponseDto?> LoadDto(int id)
        {
            var entity = await FullQuery().FirstOrDefaultAsync(r => r.Id == id);
            return entity is null ? null : ToDto(entity);
        }

        private static LeaveRequestResponseDto ToDto(LeaveRequest r)
        {
            var (statusAr, statusEn) = r.Status.GetBilingualNames();

            return new LeaveRequestResponseDto
            {
                Id = r.Id,
                WorkerId = r.WorkerId,
                WorkerNameEn = r.Worker.NameEn,
                WorkerNameAr = r.Worker.NameAr,
                RequestDate = r.RequestDate,
                DepartmentId = r.DepartmentId,
                DepartmentNameEn = r.Department.NameEn,
                DepartmentNameAr = r.Department.NameAr,
                WorkPlace = r.WorkPlace,
                JobTitle = r.JobTitle,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                DaysCount = r.EndDate.DayNumber - r.StartDate.DayNumber + 1,
                Reason = r.Reason,
                Status = (int)r.Status,
                StatusNameAr = statusAr,
                StatusNameEn = statusEn,
                ManagerId = r.ManagerId,
                ManagerNameEn = r.Manager?.NameEn,
                ManagerNameAr = r.Manager?.NameAr,
                ManagerDecisionDate = r.ManagerDecisionDate,
                HrManagerId = r.HrManagerId,
                HrManagerNameEn = r.HrManager?.NameEn,
                HrManagerNameAr = r.HrManager?.NameAr,
                HrDecisionDate = r.HrDecisionDate,
                IsActive = r.IsActive
            };
        }
    }
}