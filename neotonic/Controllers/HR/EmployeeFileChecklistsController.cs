using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.HR;
using neotonic.Models.HR;
// plus the usings for AppDbContext and your shared ChangeStatusDto

namespace neotonic.Controllers.HR
{
    [ApiController]
    [Route("api/hr/employee-file-checklists")]
    [Authorize(Roles = "Admin,Manager")] // adjust to the roles that may see HR data
    public class EmployeeFileChecklistsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EmployeeFileChecklistsController(AppDbContext db) => _db = db;

        // The fixed items, so the front end can render the form
        [HttpGet("items")]
        public IActionResult GetItems() => Ok(FileChecklistItems.All);

        // search: employee name; complete: true = everything present, false = something missing
        [HttpGet]
        public async Task<ActionResult<List<EmployeeFileChecklistResponseDto>>> GetAll(
            [FromQuery] string? search, [FromQuery] bool? complete,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = _db.EmployeeFileChecklists.AsNoTracking().Include(c => c.Items).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c => c.EmployeeName.Contains(s));
            }

            if (complete == true) query = query.Where(c => c.Items.All(i => i.IsPresent));
            if (complete == false) query = query.Where(c => c.Items.Any(i => !i.IsPresent));
            if (from.HasValue) query = query.Where(c => c.ReviewDate >= from);
            if (to.HasValue) query = query.Where(c => c.ReviewDate <= to);

            var list = await query.OrderByDescending(c => c.ReviewDate)
                .ThenByDescending(c => c.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmployeeFileChecklistResponseDto>> GetById(int id)
        {
            var entity = await _db.EmployeeFileChecklists.AsNoTracking().Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == id);
            return entity is null ? NotFound() : Ok(ToDto(entity));
        }

        [HttpPost]
        public async Task<ActionResult<EmployeeFileChecklistResponseDto>> Create(SaveEmployeeFileChecklistDto dto)
        {
            var reviewDate = dto.ReviewDate ?? DateOnly.FromDateTime(DateTime.Today);

            var error = Validate(dto, reviewDate);
            if (error != null) return BadRequest(new { message = error });

            var entity = new EmployeeFileChecklist
            {
                Items = dto.Items.Select(i => new EmployeeFileChecklistItem
                {
                    ItemNumber = i.ItemNumber,
                    IsPresent = i.IsPresent
                }).ToList()
            };
            Apply(entity, dto, reviewDate);

            _db.EmployeeFileChecklists.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<EmployeeFileChecklistResponseDto>> Update(int id, SaveEmployeeFileChecklistDto dto)
        {
            var entity = await _db.EmployeeFileChecklists.Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (entity is null) return NotFound();

            var reviewDate = dto.ReviewDate ?? entity.ReviewDate;

            var error = Validate(dto, reviewDate);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto, reviewDate);

            // Validate guarantees every item is present once,
            // so the existing rows are edited in place.
            foreach (var item in entity.Items)
            {
                item.IsPresent = dto.Items.First(i => i.ItemNumber == item.ItemNumber).IsPresent;
            }

            // cleared when nothing is missing
            if (entity.Items.All(i => i.IsPresent)) entity.CompletionDeadline = null;

            await _db.SaveChangesAsync();
            return Ok(ToDto(entity));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.EmployeeFileChecklists.FindAsync(id);
            if (entity is null) return NotFound();

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (items are removed by cascade)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.EmployeeFileChecklists.FindAsync(id);
            if (entity is null) return NotFound();

            _db.EmployeeFileChecklists.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private static string? Validate(SaveEmployeeFileChecklistDto dto, DateOnly reviewDate)
        {
            if (string.IsNullOrWhiteSpace(dto.EmployeeName))
                return "EmployeeName is required.";

            var expected = FileChecklistItems.All.Count;
            if (dto.Items is null || dto.Items.Count != expected)
                return $"Exactly {expected} items are required, one per checklist line.";

            var numbers = dto.Items.Select(i => i.ItemNumber).ToHashSet();
            if (numbers.Count != expected || !FileChecklistItems.All.All(i => numbers.Contains(i.Number)))
                return $"Each item number (1-{expected}) must appear exactly once.";

            if (dto.CompletionDeadline.HasValue && dto.CompletionDeadline.Value < reviewDate)
                return "CompletionDeadline cannot be before the review date.";

            return null;
        }

        // Copies the header fields (not the items) from the DTO
        private static void Apply(EmployeeFileChecklist entity, SaveEmployeeFileChecklistDto dto, DateOnly reviewDate)
        {
            entity.EmployeeName = dto.EmployeeName.Trim();
            entity.ReviewDate = reviewDate;

            // nothing to complete when every item is present
            entity.CompletionDeadline = dto.Items.All(i => i.IsPresent) ? null : dto.CompletionDeadline;
        }

        private static EmployeeFileChecklistResponseDto ToDto(EmployeeFileChecklist c)
        {
            var items = c.Items.OrderBy(i => i.ItemNumber).Select(i =>
            {
                var definition = FileChecklistItems.All.First(x => x.Number == i.ItemNumber);
                return new FileChecklistItemResponseDto
                {
                    ItemNumber = i.ItemNumber,
                    TextAr = definition.TextAr,
                    TextEn = definition.TextEn,
                    IsPresent = i.IsPresent
                };
            }).ToList();

            var present = items.Count(i => i.IsPresent);
            var missing = items.Count - present;
            var today = DateOnly.FromDateTime(DateTime.Today);

            return new EmployeeFileChecklistResponseDto
            {
                Id = c.Id,
                EmployeeName = c.EmployeeName,
                ReviewDate = c.ReviewDate,
                CompletionDeadline = c.CompletionDeadline,
                PresentCount = present,
                MissingCount = missing,
                IsComplete = missing == 0,
                IsOverdue = missing > 0 && c.CompletionDeadline.HasValue && c.CompletionDeadline.Value < today,
                IsActive = c.IsActive,
                Items = items
            };
        }
    }
}