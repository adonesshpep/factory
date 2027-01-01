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
    [Route("api/hr/attendance-sheets")]
    [Authorize(Roles = "Admin,Manager")] // adjust to the roles that may see HR data
    public class AttendanceSheetsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AttendanceSheetsController(AppDbContext db) => _db = db;

        // Present / Absent / Leave / Sick Leave / Day Off
        [HttpGet("statuses")]
        public IActionResult GetStatuses() => Ok(EnumExtensions.GetOptions<AttendanceStatus>());

        // Headers only (no rows), newest month first
        [HttpGet]
        public async Task<ActionResult<List<AttendanceSheetResponseDto>>> GetAll(
            [FromQuery] int? year, [FromQuery] int? month, [FromQuery] AttendanceSheetStatus? status)
        {
            var query = HeaderQuery();

            if (year.HasValue) query = query.Where(s => s.Year == year);
            if (month.HasValue) query = query.Where(s => s.Month == month);
            if (status.HasValue) query = query.Where(s => s.Status == status);

            var list = await query.OrderByDescending(s => s.Year)
                .ThenByDescending(s => s.Month).ToListAsync();

            return Ok(list.Select(s => ToDto(s, includeRows: false)));
        }

        // The whole grid: one row per employee, each with its days
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AttendanceSheetResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<AttendanceSheetResponseDto>> Create(CreateAttendanceSheetDto dto)
        {
            if (!await _db.Workers.AnyAsync(w => w.Id == dto.PreparedById))
                return BadRequest(new { message = "Preparer not found." });

            if (await _db.AttendanceSheets.AnyAsync(s => s.IsActive && s.Year == dto.Year && s.Month == dto.Month))
                return BadRequest(new { message = "An active sheet already exists for this month." });

            var entity = new AttendanceSheet
            {
                Year = dto.Year,
                Month = dto.Month,
                PreparedById = dto.PreparedById
            };

            _db.AttendanceSheets.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDto(entity.Id));
        }

        // Changes the preparer (draft only)
        [HttpPut("{id:int}")]
        public async Task<ActionResult<AttendanceSheetResponseDto>> Update(int id, UpdateAttendanceSheetDto dto)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            var editError = EditableError(sheet);
            if (editError != null) return BadRequest(new { message = editError });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.PreparedById))
                return BadRequest(new { message = "Preparer not found." });

            sheet.PreparedById = dto.PreparedById;
            await _db.SaveChangesAsync();

            return Ok(await LoadDto(id));
        }

        // Creates or updates the listed cells (draft only)
        [HttpPut("{id:int}/entries")]
        public async Task<ActionResult<AttendanceSheetResponseDto>> SaveEntries(int id, SaveAttendanceEntriesDto dto)
        {
            var sheet = await _db.AttendanceSheets.Include(s => s.Entries)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (sheet is null) return NotFound();

            var editError = EditableError(sheet);
            if (editError != null) return BadRequest(new { message = editError });

            var error = await ValidateEntries(sheet, dto.Entries);
            if (error != null) return BadRequest(new { message = error });

            foreach (var incoming in dto.Entries)
            {
                var entry = sheet.Entries.FirstOrDefault(e =>
                    e.WorkerId == incoming.WorkerId && e.EntryDate == incoming.Date);

                if (entry is null)
                {
                    entry = new AttendanceEntry { WorkerId = incoming.WorkerId, EntryDate = incoming.Date };
                    sheet.Entries.Add(entry);
                }

                entry.Status = incoming.Status;
                entry.CheckIn = incoming.CheckIn;
                entry.CheckOut = incoming.CheckOut;
                entry.Note = string.IsNullOrWhiteSpace(incoming.Note) ? null : incoming.Note.Trim();
            }

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Removes one cell (workerId + date) or the whole row of an employee (workerId only)
        [HttpDelete("{id:int}/entries")]
        public async Task<IActionResult> DeleteEntries(int id, [FromQuery] int workerId, [FromQuery] DateOnly? date)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            var editError = EditableError(sheet);
            if (editError != null) return BadRequest(new { message = editError });

            var query = _db.AttendanceEntries.Where(e => e.AttendanceSheetId == id && e.WorkerId == workerId);
            if (date.HasValue) query = query.Where(e => e.EntryDate == date);

            var deleted = await query.ExecuteDeleteAsync();
            return deleted == 0 ? NotFound() : NoContent();
        }

        // The quality manager approves the sheet (locks it)
        [HttpPut("{id:int}/approval")]
        public async Task<ActionResult<AttendanceSheetResponseDto>> Approve(int id, AttendanceApprovalDto dto)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            var editError = EditableError(sheet);
            if (editError != null) return BadRequest(new { message = editError });

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.ApprovedById))
                return BadRequest(new { message = "Approver not found." });

            if (!await _db.AttendanceEntries.AnyAsync(e => e.AttendanceSheetId == id))
                return BadRequest(new { message = "An empty sheet cannot be approved." });

            sheet.Status = AttendanceSheetStatus.Approved;
            sheet.ApprovedById = dto.ApprovedById;
            sheet.ApprovalDate = DateOnly.FromDateTime(DateTime.Today);

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Back to draft, for corrections after approval
        [HttpPut("{id:int}/reopen")]
        public async Task<ActionResult<AttendanceSheetResponseDto>> Reopen(int id)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            if (!sheet.IsActive || sheet.Status != AttendanceSheetStatus.Approved)
                return BadRequest(new { message = "Only an active approved sheet can be reopened." });

            sheet.Status = AttendanceSheetStatus.Draft;
            sheet.ApprovedById = null;
            sheet.ApprovalDate = null;

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            if (dto.IsActive && !sheet.IsActive &&
                await _db.AttendanceSheets.AnyAsync(s => s.Id != id && s.IsActive &&
                                                         s.Year == sheet.Year && s.Month == sheet.Month))
            {
                return BadRequest(new { message = "Another active sheet already exists for this month." });
            }

            sheet.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (draft only, entries are removed by cascade)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var sheet = await _db.AttendanceSheets.FindAsync(id);
            if (sheet is null) return NotFound();

            if (sheet.Status == AttendanceSheetStatus.Approved)
                return BadRequest(new { message = "Approved sheets cannot be deleted, deactivate it instead." });

            _db.AttendanceSheets.Remove(sheet);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<AttendanceSheet> HeaderQuery() =>
            _db.AttendanceSheets.AsNoTracking()
                .Include(s => s.PreparedBy)
                .Include(s => s.ApprovedBy);

        private static string? EditableError(AttendanceSheet sheet)
        {
            if (!sheet.IsActive) return "This sheet is deactivated.";
            if (sheet.Status != AttendanceSheetStatus.Draft) return "Approved sheets are locked, reopen it first.";
            return null;
        }

        private async Task<string?> ValidateEntries(AttendanceSheet sheet, List<AttendanceEntryDto> entries)
        {
            if (entries is null || entries.Count == 0)
                return "At least one entry is required.";

            if (entries.Any(e => e.Date.Year != sheet.Year || e.Date.Month != sheet.Month))
                return $"All dates must be inside {sheet.Year}-{sheet.Month:00}.";

            if (entries.Any(e => !Enum.IsDefined(e.Status)))
                return "Status is not valid.";

            if (entries.GroupBy(e => new { e.WorkerId, e.Date }).Any(g => g.Count() > 1))
                return "The same employee and date appear more than once in the request.";

            if (entries.Any(e => e.Status != AttendanceStatus.Present && (e.CheckIn != null || e.CheckOut != null)))
                return "Check-in and check-out times are only allowed when the status is Present.";

            var workerIds = entries.Select(e => e.WorkerId).Distinct().ToList();
            var found = await _db.Workers.CountAsync(w => workerIds.Contains(w.Id));
            if (found != workerIds.Count)
                return "One or more workers were not found.";

            return null;
        }

        private async Task<AttendanceSheetResponseDto?> LoadDto(int id)
        {
            var sheet = await HeaderQuery()
                .Include(s => s.Entries).ThenInclude(e => e.Worker)
                .FirstOrDefaultAsync(s => s.Id == id);

            return sheet is null ? null : ToDto(sheet, includeRows: true);
        }

        private static AttendanceSheetResponseDto ToDto(AttendanceSheet s, bool includeRows)
        {
            var (statusAr, statusEn) = s.Status.GetBilingualNames();

            var dto = new AttendanceSheetResponseDto
            {
                Id = s.Id,
                Year = s.Year,
                Month = s.Month,
                PreparedById = s.PreparedById,
                PreparedByNameEn = s.PreparedBy.NameEn,
                PreparedByNameAr = s.PreparedBy.NameAr,
                Status = (int)s.Status,
                StatusNameAr = statusAr,
                StatusNameEn = statusEn,
                ApprovedById = s.ApprovedById,
                ApprovedByNameEn = s.ApprovedBy?.NameEn,
                ApprovedByNameAr = s.ApprovedBy?.NameAr,
                ApprovalDate = s.ApprovalDate,
                IsActive = s.IsActive
            };

            if (includeRows)
            {
                dto.Rows = s.Entries
                    .GroupBy(e => e.WorkerId)
                    .Select(g => new AttendanceRowDto
                    {
                        WorkerId = g.Key,
                        WorkerNameEn = g.First().Worker.NameEn,
                        WorkerNameAr = g.First().Worker.NameAr,
                        Days = g.OrderBy(e => e.EntryDate).Select(e =>
                        {
                            var (ar, en) = e.Status.GetBilingualNames();
                            return new AttendanceDayDto
                            {
                                Date = e.EntryDate,
                                Status = (int)e.Status,
                                StatusNameAr = ar,
                                StatusNameEn = en,
                                CheckIn = e.CheckIn,
                                CheckOut = e.CheckOut,
                                Note = e.Note
                            };
                        }).ToList()
                    })
                    .OrderBy(r => r.WorkerNameEn)
                    .ToList();
            }

            return dto;
        }
    }
}