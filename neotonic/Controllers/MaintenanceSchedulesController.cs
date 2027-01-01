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
    [Route("api/maintenanceschedules")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class MaintenanceSchedulesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public MaintenanceSchedulesController(AppDbContext context, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _notifications = notifications;
        }

        // -------------------------------------------------------------
        // Create header
        // -------------------------------------------------------------
        [Authorize(Roles = "Admin, Maintenance, Manager, Technical")]
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateMaintenanceScheduleDto dto)
        {
            var exists = await _context.MaintenanceSchedules
                .AnyAsync(s => s.Year == dto.Year && s.Status == MaintenanceScheduleStatuses.Draft && s.IsActive);
            if (exists)
                return Conflict(new { message = "A draft schedule for this year already exists|يوجد بالفعل جدول مسودة لهذه السنة" });

            var schedule = new MaintenanceSchedule
            {
                Year = dto.Year,
                Status = MaintenanceScheduleStatuses.Draft
            };

            try { _context.MaintenanceSchedules.Add(schedule); await _context.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A schedule for this year already exists|يوجد بالفعل جدول لهذه السنة" });
            }

            await _audit.LogAsync(User, "CreateMaintenanceSchedule",
                $"Created maintenance schedule for year {schedule.Year} (Id: {schedule.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(schedule.Id));
        }

        // -------------------------------------------------------------
        // Bulk replace details (the whole grid)
        // -------------------------------------------------------------
        [Authorize(Roles = "Admin, Maintenance, Manager, Technical")]
        [HttpPut("{id}/details")]
        public async Task<IActionResult> ReplaceDetails(int id, UpdateMaintenanceScheduleDetailsDto dto)
        {
            var schedule = await _context.MaintenanceSchedules
                .Include(s => s.Details)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (schedule is null) return NotFound(new { message = "Maintenance schedule not found|جدول الصيانة غير موجود" });

            if (schedule.Status == MaintenanceScheduleStatuses.Archived)
                return Conflict(new { message = "Archived schedules cannot be edited|لا يمكن تعديل الجداول المؤرشفة" });

            // Duplicate check within payload
            var keys = dto.Details.Select(d => (d.MachineId, d.Month, d.Week)).ToList();
            if (keys.Distinct().Count() != keys.Count)
                return BadRequest(new { message = "The same (machine, month, week) appears twice|نفس (الآلة، الشهر، الأسبوع) مكرر" });

            // Validate every machine exists
            var machineIds = dto.Details.Select(d => d.MachineId).Distinct().ToList();
            var validMachineIds = await _context.Machines
                .Where(m => machineIds.Contains(m.Id) && m.IsActive)
                .Select(m => m.Id).ToListAsync();
            var invalid = machineIds.Except(validMachineIds).ToList();
            if (invalid.Count > 0)
                return BadRequest(new { message = $"Machines do not exist or are inactive: {string.Join(", ", invalid)}|الآلات غير موجودة أو غير نشطة: {string.Join(", ", invalid)}" });

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var existingByKey = schedule.Details
                    .ToDictionary(d => (d.MachineId, d.Month, d.Week));

                var incomingByKey = dto.Details
                    .GroupBy(d => (d.MachineId, d.Month, d.Week))
                    .ToDictionary(g => g.Key, g => g.First());

                // Remove cells not in the incoming payload
                var toRemove = schedule.Details
                    .Where(d => !incomingByKey.ContainsKey((d.MachineId, d.Month, d.Week)))
                    .ToList();
                _context.MaintenanceScheduleDetails.RemoveRange(toRemove);

                // Update existing, add new
                foreach (var kv in incomingByKey)
                {
                    if (existingByKey.TryGetValue(kv.Key, out var existing))
                    {
                        var newNotes = string.IsNullOrWhiteSpace(kv.Value.Notes) ? null : kv.Value.Notes.Trim();
                        if (existing.Notes != newNotes) existing.Notes = newNotes;
                    }
                    else
                    {
                        _context.MaintenanceScheduleDetails.Add(new MaintenanceScheduleDetail
                        {
                            MaintenanceScheduleId = schedule.Id,
                            MachineId = kv.Key.MachineId,
                            Month = kv.Key.Month,
                            Week = kv.Key.Week,
                            Notes = string.IsNullOrWhiteSpace(kv.Value.Notes) ? null : kv.Value.Notes.Trim()
                        });
                    }
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(User, "ReplaceMaintenanceScheduleDetails",
                    $"Replaced details of schedule {schedule.Year} (Id: {schedule.Id}, {incomingByKey.Count} cell(s))",
                    HttpContext.Connection.RemoteIpAddress?.ToString());

                return Ok(await ToResponseDto(schedule.Id));
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        // -------------------------------------------------------------
        // Change status (Draft -> Active -> Archived)
        // -------------------------------------------------------------
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> ChangeScheduleStatus(int id, ChangeScheduleStatusDto dto)
        {
            var schedule = await _context.MaintenanceSchedules.FindAsync(id);
            if (schedule is null) return NotFound(new { message = "Maintenance schedule not found|جدول الصيانة غير موجود" });

            var targetStatus = dto.Status!.Value;

            // Only one Active per year
            if (targetStatus == MaintenanceScheduleStatuses.Active)
            {
                var existingActive = await _context.MaintenanceSchedules
                    .AnyAsync(s => s.Year == schedule.Year
                                   && s.Id != schedule.Id
                                   && s.Status == MaintenanceScheduleStatuses.Active
                                   && s.IsActive);
                if (existingActive)
                    return Conflict(new { message = "Another active schedule already exists for this year|يوجد بالفعل جدول نشط آخر لهذه السنة" });
            }

            try
            {
                schedule.Status = targetStatus;
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "Another active schedule already exists for this year|يوجد بالفعل جدول نشط آخر لهذه السنة" });
            }

            await _audit.LogAsync(User, "ChangeMaintenanceScheduleStatus",
                $"Set schedule {schedule.Year} (Id: {schedule.Id}) to status {targetStatus}",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(schedule.Id));
        }

        // -------------------------------------------------------------
        // Mark a cell as completed
        // -------------------------------------------------------------
        [HttpPut("details/{detailId}/complete")]
        public async Task<IActionResult> CompleteDetail(int detailId)
        {
            var detail = await _context.MaintenanceScheduleDetails
                .Include(d => d.MaintenanceSchedule)
                .FirstOrDefaultAsync(d => d.Id == detailId);
            if (detail is null) return NotFound(new { message = "Schedule detail not found|تفصيل الجدول غير موجود" });

            if (detail.CompletedAt.HasValue)
                return Conflict(new { message = "This maintenance cell is already marked as completed|خلية الصيانة هذه مُعلَّمة كمكتملة بالفعل" });

            detail.CompletedAt = DateTime.UtcNow;
            detail.CompletedByUserId = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value;
            await _context.SaveChangesAsync();

            // E1: Completing a scheduled maintenance cell closes its Maintenance reminder Action task.
            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.MaintenanceScheduled, detail.Id);

            await _audit.LogAsync(User, "CompleteMaintenanceScheduleDetail",
                $"Marked maintenance cell as completed (DetailId: {detail.Id}, MachineId: {detail.MachineId}, {detail.Month}/{detail.Week})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Maintenance cell marked as completed|تم تعليم خلية الصيانة كمكتملة" });
        }

        // -------------------------------------------------------------
        // Read
        // -------------------------------------------------------------
        [HttpGet("index")]
        public async Task<IActionResult> Index([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
            [FromQuery] int? year = null, [FromQuery] MaintenanceScheduleStatuses? status = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.MaintenanceSchedules.AsQueryable();
            if (year.HasValue) query = query.Where(s => s.Year == year.Value);
            if (status.HasValue) query = query.Where(s => s.Status == status.Value);

            var ordered = query.OrderByDescending(s => s.Year).ThenByDescending(s => s.Id);
            var totalCount = await ordered.CountAsync();
            var schedules = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            var items = schedules.Select(s =>
            {
                var (ar, en) = s.Status.GetBilingualNames();
                return new MaintenanceScheduleResponseDto
                {
                    Id = s.Id,
                    Year = s.Year,
                    Status = s.Status,
                    StatusNameEn = en,
                    StatusNameAr = ar,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    Details = new()
                };
            }).ToList();

            return Ok(new PagedResultDto<MaintenanceScheduleResponseDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var exists = await _context.MaintenanceSchedules.AnyAsync(s => s.Id == id);
            if (!exists) return NotFound(new { message = "Maintenance schedule not found|جدول الصيانة غير موجود" });
            return Ok(await ToResponseDto(id));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("status/{id}")]
        public async Task<IActionResult> ChangeActive(int id, ChangeStatusDto dto)
        {
            var schedule = await _context.MaintenanceSchedules.FindAsync(id);
            if (schedule is null) return NotFound(new { message = "Maintenance schedule not found|جدول الصيانة غير موجود" });

            schedule.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, dto.IsActive ? "ActivateMaintenanceSchedule" : "DeactivateMaintenanceSchedule",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} maintenance schedule for year {schedule.Year} (Id: {schedule.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Maintenance schedule {(dto.IsActive ? "activated" : "deactivated")} successfully|جدول الصيانة {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var schedule = await _context.MaintenanceSchedules.FindAsync(id);
            if (schedule is null) return NotFound(new { message = "Maintenance schedule not found|جدول الصيانة غير موجود" });

            var detailIds = await _context.MaintenanceScheduleDetails
                .Where(d => d.MaintenanceScheduleId == schedule.Id)
                .Select(d => d.Id)
                .ToListAsync();

            _context.MaintenanceSchedules.Remove(schedule);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(schedule);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneForIdsAsync(NotificationRelatedTypes.MaintenanceScheduled, detailIds);

            await _audit.LogAsync(User, "DeleteMaintenanceSchedule",
                $"Deleted maintenance schedule for year {schedule.Year} (Id: {schedule.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Maintenance schedule deleted successfully|تم حذف جدول الصيانة بنجاح" });
        }

        // -------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------
        private async Task<MaintenanceScheduleResponseDto> ToResponseDto(int id)
        {
            var schedule = await _context.MaintenanceSchedules
                .Include(s => s.Details).ThenInclude(d => d.Machine)
                .FirstAsync(s => s.Id == id);

            var (ar, en) = schedule.Status.GetBilingualNames();

            return new MaintenanceScheduleResponseDto
            {
                Id = schedule.Id,
                Year = schedule.Year,
                Status = schedule.Status,
                StatusNameEn = en,
                StatusNameAr = ar,
                IsActive = schedule.IsActive,
                CreatedAt = schedule.CreatedAt,
                Details = schedule.Details
                    .OrderBy(d => d.MachineId).ThenBy(d => d.Month).ThenBy(d => d.Week)
                    .Select(d => new MaintenanceScheduleDetailResponseDto
                    {
                        Id = d.Id,
                        MachineId = d.MachineId,
                        MachineNumber = d.Machine.MachineNumber,
                        MachineNameEn = d.Machine.NameEn,
                        MachineNameAr = d.Machine.NameAr,
                        Month = d.Month,
                        Week = d.Week,
                        Notes = d.Notes,
                        CompletedAt = d.CompletedAt,
                        CompletedByUserId = d.CompletedByUserId
                    }).ToList()
            };
        }
    }
}