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
    [Route("api/hr/job-applications")]
    [Authorize(Roles = "Admin,Manager")] // adjust: this data is sensitive, keep it to the HR roles
    public class JobApplicationsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public JobApplicationsController(AppDbContext db) => _db = db;

        // Options for the dropdowns / radio buttons of the form
        [HttpGet("skill-levels")]
        public IActionResult GetSkillLevels() => Ok(EnumExtensions.GetOptions<SkillLevel>());

        [HttpGet("marital-statuses")]
        public IActionResult GetMaritalStatuses() => Ok(EnumExtensions.GetOptions<MaritalStatus>());

        // search: name, phone or position; from/to: application date
        [HttpGet]
        public async Task<ActionResult<List<JobApplicationResponseDto>>> GetAll(
            [FromQuery] string? search, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = _db.JobApplications.AsNoTracking().Include(a => a.Languages).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(a =>
                    a.FirstName.Contains(s) || a.FatherName.Contains(s) || a.LastName.Contains(s) ||
                    a.PositionApplied.Contains(s) || a.PhoneNumber.Contains(s));
            }

            if (from.HasValue) query = query.Where(a => a.ApplicationDate >= from);
            if (to.HasValue) query = query.Where(a => a.ApplicationDate <= to);

            var list = await query.OrderByDescending(a => a.ApplicationDate)
                .ThenByDescending(a => a.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<JobApplicationResponseDto>> GetById(int id)
        {
            var entity = await _db.JobApplications.AsNoTracking().Include(a => a.Languages)
                .FirstOrDefaultAsync(a => a.Id == id);
            return entity is null ? NotFound() : Ok(ToDto(entity));
        }

        [HttpPost]
        public async Task<ActionResult<JobApplicationResponseDto>> Create(SaveJobApplicationDto dto)
        {
            var error = Validate(dto);
            if (error != null) return BadRequest(new { message = error });

            var entity = new JobApplication();
            Apply(entity, dto);

            _db.JobApplications.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, ToDto(entity));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<JobApplicationResponseDto>> Update(int id, SaveJobApplicationDto dto)
        {
            var entity = await _db.JobApplications.Include(a => a.Languages)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (entity is null) return NotFound();

            var error = Validate(dto);
            if (error != null) return BadRequest(new { message = error });

            // the list of languages is replaced
            _db.JobApplicationLanguages.RemoveRange(entity.Languages);
            entity.Languages.Clear();

            Apply(entity, dto);
            await _db.SaveChangesAsync();

            return Ok(ToDto(entity));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.JobApplications.FindAsync(id);
            if (entity is null) return NotFound();

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (languages are removed by cascade)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.JobApplications.FindAsync(id);
            if (entity is null) return NotFound();

            _db.JobApplications.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private static string? Validate(SaveJobApplicationDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.PositionApplied)) return "PositionApplied is required.";
            if (string.IsNullOrWhiteSpace(dto.FirstName)) return "FirstName is required.";
            if (string.IsNullOrWhiteSpace(dto.FatherName)) return "FatherName is required.";
            if (string.IsNullOrWhiteSpace(dto.LastName)) return "LastName is required.";
            if (string.IsNullOrWhiteSpace(dto.PhoneNumber)) return "PhoneNumber is required.";

            if (dto.BirthDate.HasValue && dto.BirthDate.Value >= DateOnly.FromDateTime(DateTime.Today))
                return "BirthDate must be in the past.";

            if (dto.MaritalStatus.HasValue && !Enum.IsDefined(dto.MaritalStatus.Value))
                return "MaritalStatus is not valid.";

            if (dto.ComputerProficiency.HasValue && !Enum.IsDefined(dto.ComputerProficiency.Value))
                return "ComputerProficiency is not valid.";

            if (dto.HasDiseases && string.IsNullOrWhiteSpace(dto.DiseasesDescription))
                return "DiseasesDescription is required when the applicant reports an illness.";

            var languages = dto.Languages ?? new();
            if (languages.Any(l => string.IsNullOrWhiteSpace(l.LanguageName)))
                return "Every language needs a name.";

            if (languages.Any(l => !Enum.IsDefined(l.Proficiency)))
                return "A language proficiency is not valid.";

            if (languages.Select(l => l.LanguageName.Trim().ToLowerInvariant()).Distinct().Count() != languages.Count)
                return "A language cannot be listed twice.";

            return null;
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // Copies the fields from the DTO and cleans up the follow-up fields
        private static void Apply(JobApplication entity, SaveJobApplicationDto dto)
        {
            entity.PositionApplied = dto.PositionApplied.Trim();

            entity.FirstName = dto.FirstName.Trim();
            entity.FatherName = dto.FatherName.Trim();
            entity.LastName = dto.LastName.Trim();
            entity.MotherName = NormalizeText(dto.MotherName);
            entity.BirthPlace = NormalizeText(dto.BirthPlace);
            entity.BirthDate = dto.BirthDate;
            entity.CurrentResidence = NormalizeText(dto.CurrentResidence);
            entity.PhoneNumber = dto.PhoneNumber.Trim();

            entity.CompletedMilitaryService = dto.CompletedMilitaryService;
            entity.MaritalStatus = dto.MaritalStatus;
            entity.FamilyMembersCount = dto.MaritalStatus == MaritalStatus.Married ? dto.FamilyMembersCount : null;
            entity.Smokes = dto.Smokes;
            entity.HasDiseases = dto.HasDiseases;
            entity.DiseasesDescription = dto.HasDiseases ? NormalizeText(dto.DiseasesDescription) : null;

            entity.Qualification = NormalizeText(dto.Qualification);
            entity.GraduationYear = dto.GraduationYear;
            entity.GraduationGrade = NormalizeText(dto.GraduationGrade);
            entity.PostgraduateStudies = NormalizeText(dto.PostgraduateStudies);
            entity.ComputerProficiency = dto.ComputerProficiency;
            entity.ComputerPrograms = NormalizeText(dto.ComputerPrograms);
            entity.ExperienceAndSkills = NormalizeText(dto.ExperienceAndSkills);

            entity.WorkedBefore = dto.WorkedBefore;
            entity.PreviousWorkField = dto.WorkedBefore ? NormalizeText(dto.PreviousWorkField) : null;
            entity.ReasonForLeaving = dto.WorkedBefore ? NormalizeText(dto.ReasonForLeaving) : null;

            entity.WhyThisCompany = NormalizeText(dto.WhyThisCompany);
            entity.KnowsWorkSystem = dto.KnowsWorkSystem;

            entity.ApplicationDate = dto.ApplicationDate
                ?? (entity.ApplicationDate == default ? DateOnly.FromDateTime(DateTime.Today) : entity.ApplicationDate);

            entity.HrNotes = NormalizeText(dto.HrNotes);
            entity.ManagementNotes = NormalizeText(dto.ManagementNotes);

            foreach (var language in dto.Languages ?? new())
            {
                entity.Languages.Add(new JobApplicationLanguage
                {
                    LanguageName = language.LanguageName.Trim(),
                    Proficiency = language.Proficiency
                });
            }
        }

        private static (string? Ar, string? En) NamesOrNull<TEnum>(TEnum? value) where TEnum : struct, Enum =>
            value.HasValue ? value.Value.GetBilingualNames() : (null, null);

        private static JobApplicationResponseDto ToDto(JobApplication a)
        {
            var (maritalAr, maritalEn) = NamesOrNull(a.MaritalStatus);
            var (computerAr, computerEn) = NamesOrNull(a.ComputerProficiency);

            return new JobApplicationResponseDto
            {
                Id = a.Id,
                SerialNumber = a.Id,
                PositionApplied = a.PositionApplied,
                FirstName = a.FirstName,
                FatherName = a.FatherName,
                LastName = a.LastName,
                MotherName = a.MotherName,
                BirthPlace = a.BirthPlace,
                BirthDate = a.BirthDate,
                CurrentResidence = a.CurrentResidence,
                PhoneNumber = a.PhoneNumber,
                CompletedMilitaryService = a.CompletedMilitaryService,
                MaritalStatus = a.MaritalStatus.HasValue ? (int)a.MaritalStatus.Value : null,
                MaritalStatusNameAr = maritalAr,
                MaritalStatusNameEn = maritalEn,
                FamilyMembersCount = a.FamilyMembersCount,
                Smokes = a.Smokes,
                HasDiseases = a.HasDiseases,
                DiseasesDescription = a.DiseasesDescription,
                Qualification = a.Qualification,
                GraduationYear = a.GraduationYear,
                GraduationGrade = a.GraduationGrade,
                PostgraduateStudies = a.PostgraduateStudies,
                Languages = a.Languages.OrderBy(l => l.Id).Select(l =>
                {
                    var (ar, en) = l.Proficiency.GetBilingualNames();
                    return new JobApplicationLanguageResponseDto
                    {
                        LanguageName = l.LanguageName,
                        Proficiency = (int)l.Proficiency,
                        ProficiencyNameAr = ar,
                        ProficiencyNameEn = en
                    };
                }).ToList(),
                ComputerProficiency = a.ComputerProficiency.HasValue ? (int)a.ComputerProficiency.Value : null,
                ComputerProficiencyNameAr = computerAr,
                ComputerProficiencyNameEn = computerEn,
                ComputerPrograms = a.ComputerPrograms,
                ExperienceAndSkills = a.ExperienceAndSkills,
                WorkedBefore = a.WorkedBefore,
                PreviousWorkField = a.PreviousWorkField,
                ReasonForLeaving = a.ReasonForLeaving,
                WhyThisCompany = a.WhyThisCompany,
                KnowsWorkSystem = a.KnowsWorkSystem,
                ApplicationDate = a.ApplicationDate,
                HrNotes = a.HrNotes,
                ManagementNotes = a.ManagementNotes,
                IsActive = a.IsActive
            };
        }
    }
}