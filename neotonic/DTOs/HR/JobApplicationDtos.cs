using neotonic.Models.HR;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class JobApplicationLanguageDto
    {
        [Required, MaxLength(100)]
        public string LanguageName { get; set; } = string.Empty;

        public SkillLevel Proficiency { get; set; }
    }

    // Used for both create and update. On update the list of languages replaces the old one.
    public class SaveJobApplicationDto
    {
        [Required, MaxLength(150)]
        public string PositionApplied { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FatherName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? MotherName { get; set; }

        [MaxLength(150)]
        public string? BirthPlace { get; set; }

        public DateOnly? BirthDate { get; set; }

        [MaxLength(250)]
        public string? CurrentResidence { get; set; }

        [Required, MaxLength(30)]
        public string PhoneNumber { get; set; } = string.Empty;

        public bool? CompletedMilitaryService { get; set; }

        public MaritalStatus? MaritalStatus { get; set; }

        // kept only when the applicant is married
        [Range(0, 50)]
        public int? FamilyMembersCount { get; set; }

        public bool Smokes { get; set; }

        public bool HasDiseases { get; set; }

        // required when HasDiseases is true
        [MaxLength(500)]
        public string? DiseasesDescription { get; set; }

        [MaxLength(150)]
        public string? Qualification { get; set; }

        [Range(1950, 2100)]
        public int? GraduationYear { get; set; }

        [MaxLength(50)]
        public string? GraduationGrade { get; set; }

        [MaxLength(300)]
        public string? PostgraduateStudies { get; set; }

        public List<JobApplicationLanguageDto> Languages { get; set; } = new();

        public SkillLevel? ComputerProficiency { get; set; }

        [MaxLength(500)]
        public string? ComputerPrograms { get; set; }

        [MaxLength(2000)]
        public string? ExperienceAndSkills { get; set; }

        public bool WorkedBefore { get; set; }

        // both are cleared when WorkedBefore is false
        [MaxLength(300)]
        public string? PreviousWorkField { get; set; }

        [MaxLength(500)]
        public string? ReasonForLeaving { get; set; }

        [MaxLength(1000)]
        public string? WhyThisCompany { get; set; }

        public bool KnowsWorkSystem { get; set; }

        // Defaults to today when not sent
        public DateOnly? ApplicationDate { get; set; }

        [MaxLength(2000)]
        public string? HrNotes { get; set; }

        [MaxLength(2000)]
        public string? ManagementNotes { get; set; }
    }

    public class JobApplicationLanguageResponseDto
    {
        public string LanguageName { get; set; } = string.Empty;
        public int Proficiency { get; set; }
        public string ProficiencyNameAr { get; set; } = string.Empty;
        public string ProficiencyNameEn { get; set; } = string.Empty;
    }

    public class JobApplicationResponseDto
    {
        public int Id { get; set; }

        // same as Id
        public int SerialNumber { get; set; }

        public string PositionApplied { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;
        public string FatherName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? MotherName { get; set; }
        public string? BirthPlace { get; set; }
        public DateOnly? BirthDate { get; set; }
        public string? CurrentResidence { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;

        public bool? CompletedMilitaryService { get; set; }

        public int? MaritalStatus { get; set; }
        public string? MaritalStatusNameAr { get; set; }
        public string? MaritalStatusNameEn { get; set; }
        public int? FamilyMembersCount { get; set; }

        public bool Smokes { get; set; }
        public bool HasDiseases { get; set; }
        public string? DiseasesDescription { get; set; }

        public string? Qualification { get; set; }
        public int? GraduationYear { get; set; }
        public string? GraduationGrade { get; set; }
        public string? PostgraduateStudies { get; set; }

        public List<JobApplicationLanguageResponseDto> Languages { get; set; } = new();

        public int? ComputerProficiency { get; set; }
        public string? ComputerProficiencyNameAr { get; set; }
        public string? ComputerProficiencyNameEn { get; set; }
        public string? ComputerPrograms { get; set; }

        public string? ExperienceAndSkills { get; set; }

        public bool WorkedBefore { get; set; }
        public string? PreviousWorkField { get; set; }
        public string? ReasonForLeaving { get; set; }

        public string? WhyThisCompany { get; set; }
        public bool KnowsWorkSystem { get; set; }

        public DateOnly ApplicationDate { get; set; }

        public string? HrNotes { get; set; }
        public string? ManagementNotes { get; set; }

        public bool IsActive { get; set; }
    }
}