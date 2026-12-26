using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using neotonic.DTOs;
using neotonic.DTOs.Responses;
namespace neotonic.Controllers
{
        [Route("api/audit-logs")]
        [ApiController]
        [Authorize(Roles = "Admin")]
        [Authorize(Policy = "ActiveUser")]
    public class AuditLogsController : ControllerBase
        {
            private readonly AppDbContext _context;

            public AuditLogsController(AppDbContext context)
            {
                _context = context;
            }
        [HttpGet("index")]
        public async Task<IActionResult> GetLogs(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string? action = null,
    [FromQuery] string? userId = null,
    [FromQuery] string? role = null,
    [FromQuery] DateTime? fromDate = null,
    [FromQuery] DateTime? toDate = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.AuditLogs
                .Include(l => l.Roles)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(action))
            {
                var a = action.Trim();
                query = query.Where(l => l.Action == a);
            }
            if (!string.IsNullOrWhiteSpace(userId))
            {
                var u = userId.Trim();
                query = query.Where(l => l.UserId == u);
            }
            if (!string.IsNullOrWhiteSpace(role))
            {
                var r = role.Trim();
                query = query.Where(l => l.Roles.Any(x => x.RoleName == r));
            }
            if (fromDate.HasValue) query = query.Where(l => l.Timestamp >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(l => l.Timestamp <= toDate.Value);

            var ordered = query.OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id);
            var totalCount = await ordered.CountAsync();

            var logs = await ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new AuditLogResponseDto
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    UserEmail = l.UserEmail,
                    Roles = l.Roles.Select(r => r.RoleName).ToList(),
                    Action = l.Action,
                    Details = l.Details,
                    IpAddress = l.IpAddress,
                    Timestamp = l.Timestamp
                })
                .ToListAsync();

            return Ok(new PagedResultDto<AuditLogResponseDto>
            {
                Items = logs,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        // Distinct action names for the front's filter dropdown
        [HttpGet("actions")]
        public async Task<IActionResult> DistinctActions()
        {
            var actions = await _context.AuditLogs
                .Select(l => l.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();
            return Ok(actions);
        }
    }
    }
