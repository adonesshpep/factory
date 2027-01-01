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
    [Route("api/hr/employment-contracts")]
    [Authorize(Roles = "Admin,Manager")] // adjust: contains personal identity data, keep it to the HR roles
    public class EmploymentContractsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EmploymentContractsController(AppDbContext db) => _db = db;

        // search: second party name or national number; from/to: contracts that overlap this period
        [HttpGet]
        public async Task<ActionResult<List<EmploymentContractResponseDto>>> GetAll(
            [FromQuery] string? search, [FromQuery] int? jobApplicationId,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = _db.EmploymentContracts.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.SecondPartyName.Contains(s) || c.SecondPartyFatherName.Contains(s) ||
                    c.SecondPartyNationalNumber.Contains(s));
            }

            if (jobApplicationId.HasValue) query = query.Where(c => c.JobApplicationId == jobApplicationId);
            if (from.HasValue) query = query.Where(c => c.EndDate >= from);
            if (to.HasValue) query = query.Where(c => c.StartDate <= to);

            var list = await query.OrderByDescending(c => c.ContractDate)
                .ThenByDescending(c => c.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmploymentContractResponseDto>> GetById(int id)
        {
            var entity = await _db.EmploymentContracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            return entity is null ? NotFound() : Ok(ToDto(entity));
        }

        [HttpPost]
        public async Task<ActionResult<EmploymentContractResponseDto>> Create(SaveEmploymentContractDto dto)
        {
            var error = await Validate(dto, null);
            if (error != null) return BadRequest(new { message = error });

            var entity = new EmploymentContract();
            Apply(entity, dto);

            _db.EmploymentContracts.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<EmploymentContractResponseDto>> Update(int id, SaveEmploymentContractDto dto)
        {
            var entity = await _db.EmploymentContracts.FindAsync(id);
            if (entity is null) return NotFound();

            var error = await Validate(dto, id);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto);
            await _db.SaveChangesAsync();

            return Ok(ToDto(entity));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.EmploymentContracts.FindAsync(id);
            if (entity is null) return NotFound();

            // re-activating must not create an overlap
            if (dto.IsActive && !entity.IsActive &&
                await HasOverlap(entity.SecondPartyNationalNumber, entity.StartDate, entity.EndDate, id))
            {
                return BadRequest(new { message = "This person already has an active contract in the same period." });
            }

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.EmploymentContracts.FindAsync(id);
            if (entity is null) return NotFound();

            _db.EmploymentContracts.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private static (DateOnly Contract, DateOnly Start) DatesOf(SaveEmploymentContractDto dto)
        {
            var contractDate = dto.ContractDate ?? DateOnly.FromDateTime(DateTime.Today);
            return (contractDate, dto.StartDate ?? contractDate);
        }

        // Another active contract of the same person whose period touches these dates
        private Task<bool> HasOverlap(string nationalNumber, DateOnly start, DateOnly end, int excludeId) =>
            _db.EmploymentContracts.AnyAsync(c =>
                c.Id != excludeId && c.IsActive && c.SecondPartyNationalNumber == nationalNumber &&
                c.StartDate <= end && c.EndDate >= start);

        private async Task<string?> Validate(SaveEmploymentContractDto dto, int? excludeId)
        {
            var first = dto.FirstParty;
            if (first is null) return "First party is required.";
            if (string.IsNullOrWhiteSpace(first.Name)) return "First party: Name is required.";
            if (string.IsNullOrWhiteSpace(first.FatherName)) return "First party: FatherName is required.";
            if (string.IsNullOrWhiteSpace(first.CompanyName)) return "First party: CompanyName is required.";
            if (string.IsNullOrWhiteSpace(first.NationalNumber)) return "First party: NationalNumber is required.";

            var second = dto.SecondParty;
            if (second is null) return "Second party is required.";
            if (string.IsNullOrWhiteSpace(second.Name)) return "Second party: Name is required.";
            if (string.IsNullOrWhiteSpace(second.FatherName)) return "Second party: FatherName is required.";
            if (string.IsNullOrWhiteSpace(second.NationalNumber)) return "Second party: NationalNumber is required.";

            var (_, start) = DatesOf(dto);
            if (dto.EndDate <= start)
                return "EndDate must be after the start date.";

            if (dto.DailyWorkingHours < 1 || dto.DailyWorkingHours > EmploymentContract.MaxDailyHours)
                return $"DailyWorkingHours must be between 1 and {EmploymentContract.MaxDailyHours}.";

            if (dto.WeeklyWorkingHours < 1 || dto.WeeklyWorkingHours > EmploymentContract.MaxWeeklyHours)
                return $"WeeklyWorkingHours must be between 1 and {EmploymentContract.MaxWeeklyHours}.";

            if (dto.JobApplicationId.HasValue &&
                !await _db.JobApplications.AnyAsync(a => a.Id == dto.JobApplicationId))
                return "Job application not found.";

            if (await HasOverlap(second.NationalNumber.Trim(), start, dto.EndDate, excludeId ?? 0))
                return "This person already has an active contract in the same period.";

            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static void Apply(EmploymentContract c, SaveEmploymentContractDto dto)
        {
            var (contractDate, start) = DatesOf(dto);
            c.ContractDate = contractDate;
            c.StartDate = start;
            c.EndDate = dto.EndDate;
            c.JobApplicationId = dto.JobApplicationId;

            var first = dto.FirstParty;
            c.FirstPartyName = first.Name.Trim();
            c.FirstPartyFatherName = first.FatherName.Trim();
            c.FirstPartyCompanyName = first.CompanyName.Trim();
            c.FirstPartyIdIssuePlace = NormalizeText(first.IdIssuePlace);
            c.FirstPartyNationalNumber = first.NationalNumber.Trim();
            c.FirstPartyAddress = NormalizeText(first.Address);

            var second = dto.SecondParty;
            c.SecondPartyName = second.Name.Trim();
            c.SecondPartyFatherName = second.FatherName.Trim();
            c.SecondPartyMotherName = NormalizeText(second.MotherName);
            c.SecondPartyNationality = NormalizeText(second.Nationality);
            c.SecondPartyIdIssuePlace = NormalizeText(second.IdIssuePlace);
            c.SecondPartyNationalNumber = second.NationalNumber.Trim();
            c.SecondPartyAddress = NormalizeText(second.Address);

            c.DailyWorkingHours = dto.DailyWorkingHours;
            c.WeeklyWorkingHours = dto.WeeklyWorkingHours;
            c.CanTransferWorkplace = dto.CanTransferWorkplace;
        }

        private static EmploymentContractResponseDto ToDto(EmploymentContract c) => new()
        {
            Id = c.Id,
            ContractDate = c.ContractDate,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            ProbationEndDate = c.StartDate.AddMonths(EmploymentContract.ProbationMonths).AddDays(-1),
            JobApplicationId = c.JobApplicationId,
            FirstParty = new EmploymentFirstPartyDto
            {
                Name = c.FirstPartyName,
                FatherName = c.FirstPartyFatherName,
                CompanyName = c.FirstPartyCompanyName,
                IdIssuePlace = c.FirstPartyIdIssuePlace,
                NationalNumber = c.FirstPartyNationalNumber,
                Address = c.FirstPartyAddress
            },
            SecondParty = new EmploymentSecondPartyDto
            {
                Name = c.SecondPartyName,
                FatherName = c.SecondPartyFatherName,
                MotherName = c.SecondPartyMotherName,
                Nationality = c.SecondPartyNationality,
                IdIssuePlace = c.SecondPartyIdIssuePlace,
                NationalNumber = c.SecondPartyNationalNumber,
                Address = c.SecondPartyAddress
            },
            DailyWorkingHours = c.DailyWorkingHours,
            WeeklyWorkingHours = c.WeeklyWorkingHours,
            CanTransferWorkplace = c.CanTransferWorkplace,
            IsActive = c.IsActive
        };
    }
}