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
    [Route("api/hr/employee-evaluations")]
    [Authorize(Roles = "Admin,Manager")] // adjust: evaluations are sensitive HR data
    public class EmployeeEvaluationsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public EmployeeEvaluationsController(AppDbContext db) => _db = db;

        // The 10 fixed criteria, so the front end can render the form
        [HttpGet("criteria")]
        public IActionResult GetCriteria() => Ok(EvaluationCriteria.All);

        // 3 months / yearly
        [HttpGet("evaluation-types")]
        public IActionResult GetEvaluationTypes() => Ok(EnumExtensions.GetOptions<EvaluationType>());

        [HttpGet]
        public async Task<ActionResult<List<EmployeeEvaluationResponseDto>>> GetAll(
            [FromQuery] int? workerId, [FromQuery] int? evaluatorId, [FromQuery] int? departmentId,
            [FromQuery] EvaluationType? evaluationType,
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            var query = FullQuery();

            if (workerId.HasValue) query = query.Where(e => e.WorkerId == workerId);
            if (evaluatorId.HasValue) query = query.Where(e => e.EvaluatorId == evaluatorId);
            if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId);
            if (evaluationType.HasValue) query = query.Where(e => e.EvaluationType == evaluationType);
            if (from.HasValue) query = query.Where(e => e.EvaluationDate >= from);
            if (to.HasValue) query = query.Where(e => e.EvaluationDate <= to);

            var list = await query.OrderByDescending(e => e.EvaluationDate)
                .ThenByDescending(e => e.Id).ToListAsync();

            return Ok(list.Select(ToDto));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EmployeeEvaluationResponseDto>> GetById(int id)
        {
            var dto = await LoadDto(id);
            return dto is null ? NotFound() : Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<EmployeeEvaluationResponseDto>> Create(SaveEmployeeEvaluationDto dto)
        {
            var error = await Validate(dto);
            if (error != null) return BadRequest(new { message = error });

            var entity = new EmployeeEvaluation
            {
                Scores = dto.Scores.Select(s => new EmployeeEvaluationScore
                {
                    CriterionNumber = s.CriterionNumber,
                    Score = s.Score
                }).ToList()
            };
            Apply(entity, dto);

            _db.EmployeeEvaluations.Add(entity);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, await LoadDto(entity.Id));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<EmployeeEvaluationResponseDto>> Update(int id, SaveEmployeeEvaluationDto dto)
        {
            var entity = await _db.EmployeeEvaluations.Include(e => e.Scores)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (entity is null) return NotFound();

            var error = await Validate(dto);
            if (error != null) return BadRequest(new { message = error });

            Apply(entity, dto);

            // Validate guarantees criteria 1..10 are each present once,
            // so the existing score rows are edited in place.
            foreach (var score in entity.Scores)
            {
                score.Score = dto.Scores.First(s => s.CriterionNumber == score.CriterionNumber).Score;
            }

            await _db.SaveChangesAsync();
            return Ok(await LoadDto(id));
        }

        // Soft delete toggle
        [HttpPut("status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
        {
            var entity = await _db.EmployeeEvaluations.FindAsync(id);
            if (entity is null) return NotFound();

            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Hard delete (scores are removed by cascade)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _db.EmployeeEvaluations.FindAsync(id);
            if (entity is null) return NotFound();

            _db.EmployeeEvaluations.Remove(entity);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // ---------- helpers ----------

        private IQueryable<EmployeeEvaluation> FullQuery() =>
            _db.EmployeeEvaluations.AsNoTracking()
                .Include(e => e.Worker)
                .Include(e => e.Evaluator)
                .Include(e => e.Department)
                .Include(e => e.Scores);

        private async Task<string?> Validate(SaveEmployeeEvaluationDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.JobTitle))
                return "JobTitle is required.";

            if (!Enum.IsDefined(dto.EvaluationType))
                return "EvaluationType is not valid.";

            if (dto.WorkerId == dto.EvaluatorId)
                return "The evaluator cannot be the employee being evaluated.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.WorkerId))
                return "Worker not found.";

            if (!await _db.Workers.AnyAsync(w => w.Id == dto.EvaluatorId))
                return "Evaluator not found.";

            if (!await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                return "Department not found.";

            var evaluationDate = dto.EvaluationDate ?? DateOnly.FromDateTime(DateTime.Today);
            if (dto.HireDate > evaluationDate)
                return "HireDate cannot be after the evaluation date.";

            var expected = EvaluationCriteria.All.Count;
            if (dto.Scores is null || dto.Scores.Count != expected)
                return $"Exactly {expected} scores are required, one per criterion.";

            var numbers = dto.Scores.Select(s => s.CriterionNumber).ToHashSet();
            if (numbers.Count != expected || !EvaluationCriteria.All.All(c => numbers.Contains(c.Number)))
                return $"Each criterion number (1-{expected}) must be scored exactly once.";

            if (dto.Scores.Any(s => s.Score < EvaluationCriteria.MinScore || s.Score > EvaluationCriteria.MaxScore))
                return $"Each score must be between {EvaluationCriteria.MinScore} and {EvaluationCriteria.MaxScore}.";

            if (dto.NeedsTraining && string.IsNullOrWhiteSpace(dto.TrainingDescription))
                return "TrainingDescription is required when the employee needs training.";

            return null;
        }

        // Copies the header fields (not the scores) from the DTO
        private static void Apply(EmployeeEvaluation entity, SaveEmployeeEvaluationDto dto)
        {
            entity.WorkerId = dto.WorkerId;
            entity.EvaluatorId = dto.EvaluatorId;
            entity.DepartmentId = dto.DepartmentId;
            entity.JobTitle = dto.JobTitle.Trim();
            entity.EvaluationType = dto.EvaluationType;
            entity.EvaluationDate = dto.EvaluationDate ?? entity.EvaluationDate;
            if (entity.EvaluationDate == default)
                entity.EvaluationDate = DateOnly.FromDateTime(DateTime.Today);
            entity.HireDate = dto.HireDate;
            entity.WarningsCount = dto.WarningsCount;
            entity.RewardsCount = dto.RewardsCount;
            entity.EmployeeComment = NormalizeText(dto.EmployeeComment);
            entity.NeedsTraining = dto.NeedsTraining;
            entity.TrainingDescription = dto.NeedsTraining ? NormalizeText(dto.TrainingDescription) : null;
            entity.RecommendJobTransfer = dto.RecommendJobTransfer;
            entity.RecommendDepartmentTransfer = dto.RecommendDepartmentTransfer;
            entity.RecommendTermination = dto.RecommendTermination;
            entity.EvaluatorOpinion = NormalizeText(dto.EvaluatorOpinion);
            entity.ManagementDecision = NormalizeText(dto.ManagementDecision);
        }

        private static string? NormalizeText(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private async Task<EmployeeEvaluationResponseDto?> LoadDto(int id)
        {
            var entity = await FullQuery().FirstOrDefaultAsync(e => e.Id == id);
            return entity is null ? null : ToDto(entity);
        }

        private static EmployeeEvaluationResponseDto ToDto(EmployeeEvaluation e)
        {
            var scores = e.Scores.OrderBy(s => s.CriterionNumber).Select(s =>
            {
                var criterion = EvaluationCriteria.All.First(c => c.Number == s.CriterionNumber);
                var (ratingAr, ratingEn) = EvaluationScoring.RatingOf(s.Score).GetBilingualNames();
                return new EvaluationScoreResponseDto
                {
                    CriterionNumber = s.CriterionNumber,
                    CriterionTextAr = criterion.TextAr,
                    CriterionTextEn = criterion.TextEn,
                    Score = s.Score,
                    RatingNameAr = ratingAr,
                    RatingNameEn = ratingEn
                };
            }).ToList();

            var total = scores.Sum(s => s.Score);
            var finalScore = EvaluationScoring.FinalScore(total, e.WarningsCount, e.RewardsCount);
            var result = EvaluationScoring.ResultOf(finalScore);
            var (resultAr, resultEn) = result.GetBilingualNames();
            var (typeAr, typeEn) = e.EvaluationType.GetBilingualNames();

            return new EmployeeEvaluationResponseDto
            {
                Id = e.Id,
                WorkerId = e.WorkerId,
                WorkerNameEn = e.Worker.NameEn,
                WorkerNameAr = e.Worker.NameAr,
                EvaluatorId = e.EvaluatorId,
                EvaluatorNameEn = e.Evaluator.NameEn,
                EvaluatorNameAr = e.Evaluator.NameAr,
                DepartmentId = e.DepartmentId,
                DepartmentNameEn = e.Department.NameEn,
                DepartmentNameAr = e.Department.NameAr,
                JobTitle = e.JobTitle,
                EvaluationType = (int)e.EvaluationType,
                EvaluationTypeNameAr = typeAr,
                EvaluationTypeNameEn = typeEn,
                EvaluationDate = e.EvaluationDate,
                HireDate = e.HireDate,
                WarningsCount = e.WarningsCount,
                RewardsCount = e.RewardsCount,
                TotalScore = total,
                FinalScore = finalScore,
                Result = (int)result,
                ResultNameAr = resultAr,
                ResultNameEn = resultEn,
                Scores = scores,
                EmployeeComment = e.EmployeeComment,
                NeedsTraining = e.NeedsTraining,
                TrainingDescription = e.TrainingDescription,
                RecommendJobTransfer = e.RecommendJobTransfer,
                RecommendDepartmentTransfer = e.RecommendDepartmentTransfer,
                RecommendTermination = e.RecommendTermination,
                EvaluatorOpinion = e.EvaluatorOpinion,
                ManagementDecision = e.ManagementDecision,
                IsActive = e.IsActive
            };
        }
    }
}