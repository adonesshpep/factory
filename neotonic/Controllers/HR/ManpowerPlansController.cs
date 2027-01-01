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
    [Route("api/hr/manpower-plans")]
    [Authorize(Roles = "Admin,Manager")] // adjust to the roles that may see HR data
    public class ManpowerPlansController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ManpowerPlansController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<ActionResult<List<ManpowerPlanResponseDto>>> GetAll(
            [FromQuery] int? year, [FromQuery] ManpowerPlanStatus? status)
        {
            var query = FullQuery();

            if (year.HasValue) query = query.Where(p => p.Year == year);
            if (status.HasValue) query = query.Where(p => p.Status == status);

            var list = await query.OrderByDescending(p => p.Year).ToListAsync();
            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ManpowerPlanResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<ManpowerPlanResponseDto>> Create(SaveManpowerPlanDto dto)
        {
            var error = await Validate(dto, null);
            if (error != null) return BadRequest(new { message = error });

            var plan = new ManpowerPlan
            {
                Year = dto.Year,
                PreparedById = dto.PreparedById,
                PreparedDate = dto.PreparedDate ?? DateOnly.FromDateTime(DateTime.Today),
                Lines = dto.Lines.Select(ToLine).ToList()
            };

            _db.ManpowerPlans.Add(plan);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = plan.Id }, await LoadDto(plan.Id));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ManpowerPlanResponseDto>> Update(int id, SaveManpowerPlanDto dto)
        {
            var plan = await _db.ManpowerPlans.Include(p => p.Lines)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (plan is null) return NotFound();

            var editError = EditableError(plan);
            if (editError != null) return BadRequest(new { message = editError });

            var error = await Validate(dto, id);
            if (error != null) return BadRequest(new { message = error });

            plan.Year = dto.Year;
            plan.PreparedById = dto.PreparedById;
            plan.PreparedDate = dto.PreparedDate ?? plan.PreparedDate;

            // departments that are no longer listed leave the plan
            var incomingIds = dto.Lines.Select(l => l.DepartmentId).ToHashSet();
            _db.ManpowerPlanLines.RemoveRange(plan.Lines.Where(l => !incomingIds.Contains(l.DepartmentId)).ToList());

            foreach (var incoming in dto.Lines)
            {
                var line = plan.Lines.FirstOrDefault(l => l.DepartmentId == incoming.DepartmentId);
                if (line is null)
                {
                    plan.Lines.Add(ToLine(incoming));
                }
                else
                {
                    ApplyLine(line, incoming);
                }
            }

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // The general manager approves the plan (locks it)
        [HttpPut("{id:int}/approval")]
        public async Task<ActionResult<ManpowerPlanResponseDto>> Approve(int id, ManpowerPlanApprovalDto dto)
        {
            var plan = await _db.ManpowerPlans.FindAsync(id);
            if (plan is null) return NotFound();

            var editError = EditableError(plan);
            if (editError != null) return BadRequest(new { message = editError });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.ApprovedById))
                return BadRequest(new { message = "Approver not found." });

            if (!await _db.ManpowerPlanLines.AnyAsync(l => l.ManpowerPlanId == id))
                return BadRequest(new { message = "An empty plan cannot be approved." });

            plan.Status = ManpowerPlanStatus.Approved;
            plan.ApprovedById = dto.ApprovedById;
            plan.ApprovalDate = DateOnly.FromDateTime(DateTime.Today);

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Back to draft, for corrections after approval
        [HttpPut("{id:int}/reopen")]
        public async Task<ActionResult<ManpowerPlanResponseDto>> Reopen(int id)
        {
            var plan = await _db.ManpowerPlans.FindAsync(id);
            if (plan is null) return NotFound();

            if (!plan.IsActive || plan.Status != ManpowerPlanStatus.Approved)
                return BadRequest(new { message = "Only an active approved plan can be reopened." });

            plan.Status = ManpowerPlanStatus.Draft;
            plan.ApprovedById = null;
            plan.ApprovalDate = null;

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var plan = await _db.ManpowerPlans.FindAsync(id);
            if (plan is null) return NotFound();

            if (dto.IsActive && !plan.IsActive &&
                await _db.ManpowerPlans.AnyAsync(p => p.Id != id && p.IsActive && p.Year == plan.Year))
            {
                return BadRequest(new { message = "Another active plan already exists for this year." });
            }

            plan.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (draft only, lines are removed by cascade)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var plan = await _db.ManpowerPlans.FindAsync(id);
            if (plan is null) return NotFound();

            if (plan.Status == ManpowerPlanStatus.Approved)
                return BadRequest(new { message = "Approved plans cannot be deleted, deactivate it instead." });

            _db.ManpowerPlans.Remove(plan);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<ManpowerPlan> FullQuery() =>
            _db.ManpowerPlans.AsNoTracking()
                .Include(p => p.PreparedBy)
                .Include(p => p.ApprovedBy)
                .Include(p => p.Lines).ThenInclude(l => l.Department);

        private static string? EditableError(ManpowerPlan plan)
        {
            if (!plan.IsActive) return "This plan is deactivated.";
            if (plan.Status != ManpowerPlanStatus.Draft) return "Approved plans are locked, reopen it first.";
            return null;
        }

        private async Task<string?> Validate(SaveManpowerPlanDto dto, int? excludeId)
        {
            if (!await _db.Workers.AnyAsync(w => w.Id == dto.PreparedById))
                return "Preparer not found.";

            var exclude = excludeId ?? 0;
            if (await _db.ManpowerPlans.AnyAsync(p => p.IsActive && p.Year == dto.Year && p.Id != exclude))
                return "An active plan already exists for this year.";

            if (dto.Lines is null || dto.Lines.Count == 0)
                return "At least one department line is required.";

            var departmentIds = dto.Lines.Select(l => l.DepartmentId).ToList();
            if (departmentIds.Distinct().Count() != departmentIds.Count)
                return "Each department can appear only once in a plan.";

            var found = await _db.Departments.CountAsync(d => departmentIds.Contains(d.Id));
            if (found != departmentIds.Count)
                return "One or more departments were not found.";

            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static ManpowerPlanLine ToLine(ManpowerPlanLineDto dto)
        {
            var line = new ManpowerPlanLine { DepartmentId = dto.DepartmentId };
            ApplyLine(line, dto);
            return line;
        }

        private static void ApplyLine(ManpowerPlanLine line, ManpowerPlanLineDto dto)
        {
            line.ExistingCount = dto.ExistingCount;
            line.NeededCount = dto.NeededCount;
            line.RequiredCompetencies = NormalizeText(dto.RequiredCompetencies);
            line.NeedTiming = NormalizeText(dto.NeedTiming);
            line.Notes = NormalizeText(dto.Notes);
        }

        private async Task<ManpowerPlanResponseDto?> LoadDto(int id)
        {
            var plan = await FullQuery().FirstOrDefaultAsync(p => p.Id == id);
            return plan is null ? null : ToDto(plan);
        }

        private static ManpowerPlanResponseDto ToDto(ManpowerPlan p)
        {
            var (statusAr, statusEn) = p.Status.GetBilingualNames();

            var lines = p.Lines.OrderBy(l => l.DepartmentId).Select(l => new ManpowerPlanLineResponseDto
            {
                DepartmentId = l.DepartmentId,
                DepartmentNameEn = l.Department.NameEn,
                DepartmentNameAr = l.Department.NameAr,
                ExistingCount = l.ExistingCount,
                NeededCount = l.NeededCount,
                TotalCount = l.ExistingCount + l.NeededCount,
                RequiredCompetencies = l.RequiredCompetencies,
                NeedTiming = l.NeedTiming,
                Notes = l.Notes
            }).ToList();

            return new ManpowerPlanResponseDto
            {
                Id = p.Id,
                Year = p.Year,
                PreparedById = p.PreparedById,
                PreparedByNameEn = p.PreparedBy.NameEn,
                PreparedByNameAr = p.PreparedBy.NameAr,
                PreparedDate = p.PreparedDate,
                Status = (int)p.Status,
                StatusNameAr = statusAr,
                StatusNameEn = statusEn,
                ApprovedById = p.ApprovedById,
                ApprovedByNameEn = p.ApprovedBy?.NameEn,
                ApprovedByNameAr = p.ApprovedBy?.NameAr,
                ApprovalDate = p.ApprovalDate,
                IsActive = p.IsActive,
                TotalExisting = lines.Sum(l => l.ExistingCount),
                TotalNeeded = lines.Sum(l => l.NeededCount),
                TotalCount = lines.Sum(l => l.TotalCount),
                Lines = lines
            };
        }
    }
}