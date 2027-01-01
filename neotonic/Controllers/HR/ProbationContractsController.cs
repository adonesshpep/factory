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
    [Route("api/hr/probation-contracts")]
    [Authorize(Roles = "Admin,Manager")] // adjust: contains ID numbers, keep it to the HR roles
    public class ProbationContractsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ProbationContractsController(AppDbContext db) => _db = db;

        // search: second party name or national ID; from/to: contracts whose probation overlaps this period
        [HttpGet]
        public async Task<ActionResult<List<ProbationContractResponseDto>>> GetAll(
            [FromQuery] string? search, [FromQuery] int? jobApplicationId,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = _db.ProbationContracts.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.SecondPartyName.Contains(s) || c.SecondPartyFatherName.Contains(s) ||
                    c.SecondPartyNationalId.Contains(s));
            }

            if (jobApplicationId.HasValue) query = query.Where(c => c.JobApplicationId == jobApplicationId);
            if (from.HasValue) query = query.Where(c => c.EndDate >= from);
            if (to.HasValue) query = query.Where(c => c.StartDate <= to);

            var list = await query.OrderByDescending(c => c.ContractDate)
                .ThenByDescending(c => c.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProbationContractResponseDto>> GetById(int id)
        {
            var entity = await _db.ProbationContracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            return entity is null ? NotFound() : Ok(ToDto(entity));
        }

        [HttpPost]
        public async Task<ActionResult<ProbationContractResponseDto>> Create(SaveProbationContractDto dto)
        {
            var error = await Validate(dto, null);
            if (error != null) return BadRequest(new { message = error });

            var entity = new ProbationContract();
            Apply(entity, dto);

            _db.ProbationContracts.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ProbationContractResponseDto>> Update(int id, SaveProbationContractDto dto)
        {
            var entity = await _db.ProbationContracts.FindAsync(id);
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
            var entity = await _db.ProbationContracts.FindAsync(id);
            if (entity is null) return NotFound();

            // re-activating must not create an overlap
            if (dto.IsActive && !entity.IsActive &&
                await HasOverlap(entity.SecondPartyNationalId, entity.StartDate, entity.EndDate, id))
            {
                return BadRequest(new { message = "This person already has an active probation contract in the same period." });
            }

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.ProbationContracts.FindAsync(id);
            if (entity is null) return NotFound();

            _db.ProbationContracts.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        // Probation period of a contract starting on this date (last day included)
        private static DateOnly EndOf(DateOnly start) =>
            start.AddMonths(ProbationContract.ProbationMonths).AddDays(-1);

        private static (DateOnly Contract, DateOnly Start) DatesOf(SaveProbationContractDto dto)
        {
            var contractDate = dto.ContractDate ?? DateOnly.FromDateTime(DateTime.Today);
            return (contractDate, dto.StartDate ?? contractDate);
        }

        // Another active contract of the same person whose probation touches this period
        private Task<bool> HasOverlap(string nationalId, DateOnly start, DateOnly end, int excludeId) =>
            _db.ProbationContracts.AnyAsync(c =>
                c.Id != excludeId && c.IsActive && c.SecondPartyNationalId == nationalId &&
                c.StartDate <= end && c.EndDate >= start);

        private async Task<string?> Validate(SaveProbationContractDto dto, int? excludeId)
        {
            var partyError = ValidateParty(dto.FirstParty, "First party") ?? ValidateParty(dto.SecondParty, "Second party");
            if (partyError != null) return partyError;

            if (dto.JobApplicationId.HasValue &&
                !await _db.JobApplications.AnyAsync(a => a.Id == dto.JobApplicationId))
                return "Job application not found.";

            var (_, start) = DatesOf(dto);
            if (await HasOverlap(dto.SecondParty.NationalIdNumber.Trim(), start, EndOf(start), excludeId ?? 0))
                return "This person already has an active probation contract in the same period.";

            return null;
        }

        private static string? ValidateParty(ContractPartyDto? party, string label)
        {
            if (party is null) return $"{label} is required.";
            if (string.IsNullOrWhiteSpace(party.Name)) return $"{label}: Name is required.";
            if (string.IsNullOrWhiteSpace(party.FatherName)) return $"{label}: FatherName is required.";
            if (string.IsNullOrWhiteSpace(party.NationalIdNumber)) return $"{label}: NationalIdNumber is required.";
            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static void Apply(ProbationContract c, SaveProbationContractDto dto)
        {
            var (contractDate, start) = DatesOf(dto);
            c.ContractDate = contractDate;
            c.StartDate = start;
            c.EndDate = EndOf(start);
            c.JobApplicationId = dto.JobApplicationId;

            var first = dto.FirstParty;
            c.FirstPartyName = first.Name.Trim();
            c.FirstPartyFatherName = first.FatherName.Trim();
            c.FirstPartyMotherName = NormalizeText(first.MotherName);
            c.FirstPartyNationalId = first.NationalIdNumber.Trim();
            c.FirstPartyBirth = NormalizeText(first.BirthPlaceAndDate);
            c.FirstPartyRegistryNumber = NormalizeText(first.RegistryNumber);
            c.FirstPartyAddress = NormalizeText(first.PermanentAddress);
            c.FirstPartyPhone = NormalizeText(first.PhoneNumber);

            var second = dto.SecondParty;
            c.SecondPartyName = second.Name.Trim();
            c.SecondPartyFatherName = second.FatherName.Trim();
            c.SecondPartyMotherName = NormalizeText(second.MotherName);
            c.SecondPartyNationalId = second.NationalIdNumber.Trim();
            c.SecondPartyBirth = NormalizeText(second.BirthPlaceAndDate);
            c.SecondPartyRegistryNumber = NormalizeText(second.RegistryNumber);
            c.SecondPartyAddress = NormalizeText(second.PermanentAddress);
            c.SecondPartyPhone = NormalizeText(second.PhoneNumber);
        }

        private static ProbationContractResponseDto ToDto(ProbationContract c) => new()
        {
            Id = c.Id,
            ContractDate = c.ContractDate,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            ProbationMonths = ProbationContract.ProbationMonths,
            JobApplicationId = c.JobApplicationId,
            FirstParty = new ContractPartyDto
            {
                Name = c.FirstPartyName,
                FatherName = c.FirstPartyFatherName,
                MotherName = c.FirstPartyMotherName,
                NationalIdNumber = c.FirstPartyNationalId,
                BirthPlaceAndDate = c.FirstPartyBirth,
                RegistryNumber = c.FirstPartyRegistryNumber,
                PermanentAddress = c.FirstPartyAddress,
                PhoneNumber = c.FirstPartyPhone
            },
            SecondParty = new ContractPartyDto
            {
                Name = c.SecondPartyName,
                FatherName = c.SecondPartyFatherName,
                MotherName = c.SecondPartyMotherName,
                NationalIdNumber = c.SecondPartyNationalId,
                BirthPlaceAndDate = c.SecondPartyBirth,
                RegistryNumber = c.SecondPartyRegistryNumber,
                PermanentAddress = c.SecondPartyAddress,
                PhoneNumber = c.SecondPartyPhone
            },
            IsActive = c.IsActive
        };
    }
}