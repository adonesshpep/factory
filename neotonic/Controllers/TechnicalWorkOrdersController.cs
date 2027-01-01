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
    [Route("api/technicalworkorders")]
    [ApiController]
    [Authorize(Policy = "ActiveUser")]
    public class TechnicalWorkOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _audit;
        private readonly INotificationService _notifications;

        public TechnicalWorkOrdersController(AppDbContext context, IAuditLogService audit, INotificationService notifications)
        {
            _context = context;
            _audit = audit;
            _notifications = notifications;
        }

        // -------------------------------------------------------------
        // Step 1 — Create
        // -------------------------------------------------------------
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateTechnicalWorkOrderDto dto)
        {
            var department = await _context.Departments.FindAsync(dto.DepartmentId);
            if (department is null || !department.IsActive)
                return BadRequest(new { message = "Department does not exist or is inactive|القسم غير موجود أو غير نشط" });

            var order = new TechnicalWorkOrder
            {
                OrderDate = dto.OrderDate ?? DateTime.UtcNow,
                DepartmentId = department.Id,
                Location = dto.Location.Trim(),
                JobNature = dto.JobNature!.Value,
                RepairNature = dto.RepairNature!.Value,
                RequiredJob = dto.RequiredJob.Trim(),
                Status = TechnicalWorkOrderStatuses.New
            };

            if (dto.Number.HasValue)
                order.Number = dto.Number.Value;

            try
            {
                _context.TechnicalWorkOrders.Add(order);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
            {
                return Conflict(new { message = "A technical work order with this number already exists|أمر شغل فني بهذا الرقم موجود بالفعل" });
            }

            // E2: New technical work order needs to be received by Technical/Maintenance.
            var (jobAr, jobEn) = order.JobNature.GetBilingualNames();
            await _notifications.NotifyRolesAsync(
                new[] { "Technical", "Maintenance" },
                $"Technical work order {order.Number} ({jobEn}) at {order.Location} needs to be received|أمر الشغل الفني {order.Number} ({jobAr}) في {order.Location} يحتاج إلى الاستلام",
                NotificationRelatedTypes.TechnicalWorkOrderCreated,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "CreateTechnicalWorkOrder",
                $"Created technical work order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // -------------------------------------------------------------
        // Step 1 — Update (only while Status = New)
        // -------------------------------------------------------------
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, UpdateTechnicalWorkOrderDto dto)
        {
            var order = await _context.TechnicalWorkOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });
            if (order.Status != TechnicalWorkOrderStatuses.New)
                return Conflict(new { message = "Cannot edit a work order after it has been received|لا يمكن تعديل أمر العمل بعد استلامه" });

            if (dto.OrderDate.HasValue) order.OrderDate = dto.OrderDate.Value;

            if (dto.DepartmentId.HasValue)
            {
                var dept = await _context.Departments.FindAsync(dto.DepartmentId.Value);
                if (dept is null || !dept.IsActive)
                    return BadRequest(new { message = "Department does not exist or is inactive|القسم غير موجود أو غير نشط" });
                order.DepartmentId = dept.Id;
            }
            if (dto.Number.HasValue && dto.Number.Value != order.Number)
            {
                var numberTaken = await _context.TechnicalWorkOrders
                    .AnyAsync(o => o.Number == dto.Number.Value && o.Id != order.Id);
                if (numberTaken)
                    return Conflict(new { message = "A technical work order with this number already exists|أمر شغل فني بهذا الرقم موجود بالفعل" });

                order.Number = dto.Number.Value;
            }
            if (!string.IsNullOrWhiteSpace(dto.Location)) order.Location = dto.Location.Trim();
            if (dto.JobNature.HasValue) order.JobNature = dto.JobNature.Value;
            if (dto.RepairNature.HasValue) order.RepairNature = dto.RepairNature.Value;
            if (!string.IsNullOrWhiteSpace(dto.RequiredJob)) order.RequiredJob = dto.RequiredJob.Trim();

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateTechnicalWorkOrder",
                $"Updated technical work order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // -------------------------------------------------------------
        // Step 2 — Receive
        // -------------------------------------------------------------
        [HttpPut("receive/{id}")]
        public async Task<IActionResult> Receive(int id, ReceiveTechnicalWorkOrderDto dto)
        {
            var order = await _context.TechnicalWorkOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });
            if (order.Status != TechnicalWorkOrderStatuses.New)
                return Conflict(new { message = "This work order has already been received|تم استلام أمر العمل هذا بالفعل" });

            order.ReceivedAt = dto.ReceivedAt!.Value;
            order.EstimatedPeriodHours = dto.EstimatedPeriodHours!.Value;
            order.Status = TechnicalWorkOrderStatuses.Received;

            // E2 done / E3 created: Received -> close "needs to be received", open "complete the job".
            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderCreated, order.Id);
            await _notifications.NotifyRolesAsync(
                new[] { "Technical", "Maintenance" },
                $"Technical work order {order.Number} received (est. {order.EstimatedPeriodHours}h); complete the job|تم استلام أمر الشغل الفني {order.Number} (المدة المقدرة {order.EstimatedPeriodHours} ساعة)؛ أكمل العمل",
                NotificationRelatedTypes.TechnicalWorkOrderReceived,
                relatedId: order.Id,
                type: NotificationKinds.Action);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "ReceiveTechnicalWorkOrder",
                $"Received technical work order '{order.Number}' (Id: {order.Id}, Estimated: {order.EstimatedPeriodHours}h)",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // -------------------------------------------------------------
        // Step 3 — Finish (first submit)
        // -------------------------------------------------------------
        [HttpPut("finish-two/{id}")]
        public async Task<IActionResult> Finish(int id, FinishTechnicalWorkOrderDto dto)
        {
            var order = await _context.TechnicalWorkOrders
                .Include(o => o.SpareParts)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });
            if (order.Status != TechnicalWorkOrderStatuses.Received)
                return Conflict(new { message = "Only a Received work order can be finished|يمكن إنهاء أمر العمل المستلم فقط" });

            var machine = await _context.Machines.FindAsync(dto.MachineId!.Value);
            if (machine is null || !machine.IsActive)
                return BadRequest(new { message = "Machine does not exist or is inactive|الآلة غير موجود أو غير نشط" });

            var technician = await _context.Workers.FindAsync(dto.TechnicianId!.Value);
            if (technician is null || !technician.IsActive)
                return BadRequest(new { message = "Technician does not exist or is inactive|Technician غير موجود أو غير نشط" });

            order.MachineId = machine.Id;
            order.FixType = dto.FixType!.Value;
            order.TechnicianId = technician.Id;
            order.RepairNotes = dto.RepairNotes.Trim();
            order.CompletedAt = DateTime.UtcNow;
            order.Status = TechnicalWorkOrderStatuses.Completed;

            _context.TechnicalWorkOrderSpareParts.RemoveRange(order.SpareParts);
            foreach (var p in dto.SpareParts)
            {
                _context.TechnicalWorkOrderSpareParts.Add(new TechnicalWorkOrderSparePart
                {
                    TechnicalWorkOrderId = order.Id,
                    Name = p.Name.Trim(),
                    SerialNumber = string.IsNullOrWhiteSpace(p.SerialNumber) ? null : p.SerialNumber.Trim(),
                    Status = p.Status!.Value,
                    Notes = string.IsNullOrWhiteSpace(p.Notes) ? null : p.Notes.Trim()
                });
            }

            // E3: Completing the job closes the 'received / complete the job' Action task.
            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderReceived, order.Id);
            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "FinishTechnicalWorkOrder",
                $"Finished technical work order '{order.Number}' (Id: {order.Id}, {dto.SpareParts.Count} spare part(s))",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }

        // -------------------------------------------------------------
        // Step 3 — Edit completion (only after Completed)
        // -------------------------------------------------------------
        [HttpPut("update-completion/{id}")]
        public async Task<IActionResult> UpdateCompletion(int id, UpdateTechnicalWorkOrderCompletionDto dto)
        {
            var order = await _context.TechnicalWorkOrders
                .Include(o => o.SpareParts)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });
            if (order.Status != TechnicalWorkOrderStatuses.Completed)
                return Conflict(new { message = "Completion can only be edited after the work order is finished|لا يمكن تعديل الإكمال إلا بعد انتهاء أمر العمل" });

            if (dto.MachineId.HasValue)
            {
                var machine = await _context.Machines.FindAsync(dto.MachineId.Value);
                if (machine is null || !machine.IsActive)
                    return BadRequest(new { message = "Machine does not exist or is inactive|الآلة غير موجود أو غير نشط" });
                order.MachineId = machine.Id;
            }

            if (dto.FixType.HasValue) order.FixType = dto.FixType.Value;

            if (dto.TechnicianId.HasValue)
            {
                var technician = await _context.Workers.FindAsync(dto.TechnicianId.Value);
                if (technician is null || !technician.IsActive)
                    return BadRequest(new { message = "Technician does not exist or is inactive|Technician غير موجود أو غير نشط" });
                order.TechnicianId = technician.Id;
            }

            if (dto.RepairNotes != null)
                order.RepairNotes = string.IsNullOrWhiteSpace(dto.RepairNotes) ? null : dto.RepairNotes.Trim();

            if (dto.SpareParts is not null)
            {
                _context.TechnicalWorkOrderSpareParts.RemoveRange(order.SpareParts);
                foreach (var p in dto.SpareParts)
                {
                    _context.TechnicalWorkOrderSpareParts.Add(new TechnicalWorkOrderSparePart
                    {
                        TechnicalWorkOrderId = order.Id,
                        Name = p.Name.Trim(),
                        SerialNumber = string.IsNullOrWhiteSpace(p.SerialNumber) ? null : p.SerialNumber.Trim(),
                        Status = p.Status!.Value,
                        Notes = string.IsNullOrWhiteSpace(p.Notes) ? null : p.Notes.Trim()
                    });
                }
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync(User, "UpdateTechnicalWorkOrderCompletion",
                $"Edited completion of technical work order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(await ToResponseDto(order.Id));
        }
        [HttpGet("next-number")]
        public async Task<IActionResult> NextNumber()
        {
            var max = await _context.TechnicalWorkOrders
                .Select(o => (long?)o.Number)
                .MaxAsync() ?? 0L;

            return Ok(new { nextNumber = max + 1 });
        }

        // -------------------------------------------------------------
        // Read
        // -------------------------------------------------------------
        [HttpGet("index")]
        public async Task<IActionResult> Index(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] TechnicalWorkOrderStatuses? status = null,
            [FromQuery] int? departmentId = null,
            [FromQuery] JobNatures? jobNature = null,
            [FromQuery] int? machineId = null,
            [FromQuery] RepairNatures? repairNature = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.TechnicalWorkOrders
                .Include(o => o.Department)
                .AsQueryable();

            if (status.HasValue) query = query.Where(o => o.Status == status.Value);
            if (departmentId.HasValue) query = query.Where(o => o.DepartmentId == departmentId.Value);
            if (jobNature.HasValue) query = query.Where(o => o.JobNature == jobNature.Value);
            if (machineId.HasValue) query = query.Where(o => o.MachineId == machineId.Value);
            if (repairNature.HasValue) query = query.Where(o => o.RepairNature == repairNature.Value);
            if (fromDate.HasValue) query = query.Where(o => o.OrderDate >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(o => o.OrderDate <= toDate.Value);

            var ordered = query.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.Id);
            var totalCount = await ordered.CountAsync();
            var orders = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            var items = orders.Select(o =>
            {
                var (statusAr, statusEn) = o.Status.GetBilingualNames();
                var (jobAr, jobEn) = o.JobNature.GetBilingualNames();
                var (repairAr, repairEn) = o.RepairNature.GetBilingualNames();

                return new TechnicalWorkOrderListItemDto
                {
                    Id = o.Id,
                    Number = o.Number,
                    OrderDate = o.OrderDate,
                    DepartmentId = o.DepartmentId,
                    DepartmentNameEn = o.Department.NameEn,
                    DepartmentNameAr = o.Department.NameAr,
                    Location = o.Location,
                    JobNature = o.JobNature,
                    JobNatureNameEn = jobEn,
                    JobNatureNameAr = jobAr,
                    RepairNature = o.RepairNature,
                    RepairNatureNameEn = repairEn,
                    RepairNatureNameAr = repairAr,
                    Status = o.Status,
                    StatusNameEn = statusEn,
                    StatusNameAr = statusAr,
                    ReceivedAt = o.ReceivedAt,
                    CompletedAt = o.CompletedAt,
                    IsActive = o.IsActive
                };
            }).ToList();

            return Ok(new PagedResultDto<TechnicalWorkOrderListItemDto>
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
            var exists = await _context.TechnicalWorkOrders.AnyAsync(o => o.Id == id);
            if (!exists) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });
            return Ok(await ToResponseDto(id));
        }
        [HttpGet("annual-report")]
        public async Task<IActionResult> AnnualReport([FromQuery] int year)
        {
            if (year < 2000 || year > 2100)
                return BadRequest(new { message = "Year must be between 2000 and 2100|يجب أن تكون السنة بين 2000 و 2100" });

            var start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = start.AddYears(1);

            var orders = await _context.TechnicalWorkOrders
                .Include(o => o.Machine)
                .Include(o => o.Department)
                .Include(o => o.Technician)
                .Where(o => o.CompletedAt.HasValue
                            && o.CompletedAt.Value >= start
                            && o.CompletedAt.Value < end)
                .ToListAsync();

            var monthNamesEn = new[]
            {
        "January","February","March","April","May","June",
        "July","August","September","October","November","December"
    };
            var monthNamesAr = new[]
            {
        "يناير","فبراير","مارس","أبريل","مايو","يونيو",
        "يوليو","أغسطس","سبتمبر","أكتوبر","نوفمبر","ديسمبر"
    };

            var report = new AnnualTechnicalWorkOrderReportDto
            {
                Year = year,
                TotalCount = orders.Count,
                Months = new List<AnnualMonthDto>()
            };

            for (int m = 1; m <= 12; m++)
            {
                var monthStart = new DateTime(year, m, 1, 0, 0, 0, DateTimeKind.Utc);
                var monthEnd = monthStart.AddMonths(1);
                int daysInMonth = DateTime.DaysInMonth(year, m);

                var monthOrders = orders
                    .Where(o => o.CompletedAt!.Value >= monthStart && o.CompletedAt.Value < monthEnd)
                    .ToList();

                var monthDto = new AnnualMonthDto
                {
                    Month = m,
                    MonthNameEn = monthNamesEn[m - 1],
                    MonthNameAr = monthNamesAr[m - 1],
                    TotalCount = monthOrders.Count,
                    Weeks = new List<AnnualWeekDto>()
                };

                for (int w = 1; w <= 4; w++)
                {
                    int startDay = (w - 1) * 7 + 1;
                    int endDay = w == 4 ? daysInMonth : w * 7;

                    var weekStart = new DateTime(year, m, startDay, 0, 0, 0, DateTimeKind.Utc);
                    var weekEndExclusive = w == 4
                        ? monthEnd
                        : new DateTime(year, m, endDay, 0, 0, 0, DateTimeKind.Utc).AddDays(1);

                    var weekOrders = monthOrders
                        .Where(o => o.CompletedAt!.Value >= weekStart && o.CompletedAt.Value < weekEndExclusive)
                        .OrderBy(o => o.CompletedAt)
                        .ThenBy(o => o.Id)
                        .ToList();

                    monthDto.Weeks.Add(new AnnualWeekDto
                    {
                        Week = w,
                        StartDay = startDay,
                        EndDay = endDay,
                        TotalCount = weekOrders.Count,
                        WorkOrders = weekOrders.Select(o =>
                        {
                            var (statusAr, statusEn) = o.Status.GetBilingualNames();
                            var (jobAr, jobEn) = o.JobNature.GetBilingualNames();
                            var (repairAr, repairEn) = o.RepairNature.GetBilingualNames();

                            string? fixAr = null, fixEn = null;
                            if (o.FixType.HasValue)
                            {
                                var (a, e) = o.FixType.Value.GetBilingualNames();
                                fixAr = a; fixEn = e;
                            }

                            return new AnnualWorkOrderItemDto
                            {
                                Id = o.Id,
                                Number = o.Number,
                                OrderDate = o.OrderDate,
                                CompletedAt = o.CompletedAt,
                                MachineId = o.MachineId!.Value,
                                MachineNumber = o.Machine!.MachineNumber,
                                MachineNameEn = o.Machine.NameEn,
                                MachineNameAr = o.Machine.NameAr,
                                DepartmentId = o.DepartmentId,
                                DepartmentNameEn = o.Department.NameEn,
                                DepartmentNameAr = o.Department.NameAr,
                                JobNature = o.JobNature,
                                JobNatureNameEn = jobEn,
                                JobNatureNameAr = jobAr,
                                RepairNature = o.RepairNature,
                                RepairNatureNameEn = repairEn,
                                RepairNatureNameAr = repairAr,
                                FixType = o.FixType,
                                FixTypeNameEn = fixEn,
                                FixTypeNameAr = fixAr,
                                TechnicianId = o.TechnicianId,
                                TechnicianNameEn = o.Technician?.NameEn,
                                TechnicianNameAr = o.Technician?.NameAr,
                                Status = o.Status,
                                StatusNameEn = statusEn,
                                StatusNameAr = statusAr
                            };
                        }).ToList()
                    });
                }

                report.Months.Add(monthDto);
            }

            return Ok(report);
        }
        // -------------------------------------------------------------
        // Status + Delete
        // -------------------------------------------------------------
        [Authorize(Roles = "Admin")]
        [HttpPut("isactive/{id}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var order = await _context.TechnicalWorkOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });

            order.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            if (!dto.IsActive)
            {
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderCreated, order.Id);
                await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderReceived, order.Id);
            }

            await _audit.LogAsync(User, dto.IsActive ? "ActivateTechnicalWorkOrder" : "DeactivateTechnicalWorkOrder",
                $"{(dto.IsActive ? "Activated" : "Deactivated")} technical work order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = $"Technical work order {(dto.IsActive ? "activated" : "deactivated")} successfully|أمر الشغل الفني {(dto.IsActive ? "تم تفعيله" : "تم تعطيله")} بنجاح" });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.TechnicalWorkOrders.FindAsync(id);
            if (order is null) return NotFound(new { message = "Technical work order not found|أمر الشغل الفني غير موجود" });

            _context.TechnicalWorkOrders.Remove(order);

            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var conflictPayload = await _context.GetDeleteConflictsAsync(order);
                return Conflict(conflictPayload);
            }

            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderCreated, order.Id);
            await _notifications.MarkRelatedDoneAsync(NotificationRelatedTypes.TechnicalWorkOrderReceived, order.Id);

            await _audit.LogAsync(User, "DeleteTechnicalWorkOrder",
                $"Deleted technical work order '{order.Number}' (Id: {order.Id})",
                HttpContext.Connection.RemoteIpAddress?.ToString());

            return Ok(new { message = "Technical work order deleted successfully|تم حذف أمر الشغل الفني بنجاح" });
        }

        // -------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------
        private async Task<TechnicalWorkOrderResponseDto> ToResponseDto(int id)
        {
            var order = await _context.TechnicalWorkOrders
                .Include(o => o.Department)
                .Include(o => o.Machine)
                .Include(o => o.Technician)
                .Include(o => o.SpareParts)
                .FirstAsync(o => o.Id == id);

            var (statusAr, statusEn) = order.Status.GetBilingualNames();
            var (jobAr, jobEn) = order.JobNature.GetBilingualNames();
            var (repairAr, repairEn) = order.RepairNature.GetBilingualNames();

            string? fixAr = null, fixEn = null;
            if (order.FixType.HasValue)
            {
                var (a, e) = order.FixType.Value.GetBilingualNames();
                fixAr = a; fixEn = e;
            }

            return new TechnicalWorkOrderResponseDto
            {
                Id = order.Id,
                Number = order.Number,
                OrderDate = order.OrderDate,
                DepartmentId = order.DepartmentId,
                DepartmentNumber = order.Department.DepartmentNumber,
                DepartmentNameEn = order.Department.NameEn,
                DepartmentNameAr = order.Department.NameAr,
                Location = order.Location,
                JobNature = order.JobNature,
                JobNatureNameEn = jobEn,
                JobNatureNameAr = jobAr,
                RepairNature = order.RepairNature,
                RepairNatureNameEn = repairEn,
                RepairNatureNameAr = repairAr,
                RequiredJob = order.RequiredJob,
                Status = order.Status,
                StatusNameEn = statusEn,
                StatusNameAr = statusAr,
                ReceivedAt = order.ReceivedAt,
                EstimatedPeriodHours = order.EstimatedPeriodHours,
                MachineId = order.MachineId,
                MachineNumber = order.Machine?.MachineNumber,
                MachineNameEn = order.Machine?.NameEn,
                MachineNameAr = order.Machine?.NameAr,
                FixType = order.FixType,
                FixTypeNameEn = fixEn,
                FixTypeNameAr = fixAr,
                TechnicianId = order.TechnicianId,
                TechnicianNumber = order.Technician?.WorkerNumber,
                TechnicianNameEn = order.Technician?.NameEn,
                TechnicianNameAr = order.Technician?.NameAr,
                RepairNotes = order.RepairNotes,
                CompletedAt = order.CompletedAt,
                SpareParts = order.SpareParts.Select(p =>
                {
                    var (psAr, psEn) = p.Status.GetBilingualNames();
                    return new SparePartResponseDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        SerialNumber = p.SerialNumber,
                        Status = p.Status,
                        StatusNameEn = psEn,
                        StatusNameAr = psAr,
                        Notes = p.Notes
                    };
                }).ToList(),
                IsActive = order.IsActive
            };
        }
    }
}