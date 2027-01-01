using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class EmploymentFirstPartyDto
    {
        // the general manager
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FatherName { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string CompanyName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? IdIssuePlace { get; set; }

        [Required, MaxLength(50)]
        public string NationalNumber { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Address { get; set; }
    }

    public class EmploymentSecondPartyDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FatherName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? MotherName { get; set; }

        [MaxLength(60)]
        public string? Nationality { get; set; }

        [MaxLength(100)]
        public string? IdIssuePlace { get; set; }

        [Required, MaxLength(50)]
        public string NationalNumber { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Address { get; set; }
    }

    // Used for both create and update
    public class SaveEmploymentContractDto
    {
        // Defaults to today when not sent
        public DateOnly? ContractDate { get; set; }

        // Defaults to the contract date when not sent
        public DateOnly? StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public int? JobApplicationId { get; set; }

        [Required]
        public EmploymentFirstPartyDto FirstParty { get; set; } = new();

        [Required]
        public EmploymentSecondPartyDto SecondParty { get; set; } = new();

        [Range(1, 9)]
        public int DailyWorkingHours { get; set; }

        [Range(1, 48)]
        public int WeeklyWorkingHours { get; set; }

        // true = the first party may move the employee to another workplace
        public bool CanTransferWorkplace { get; set; }
    }

    public class EmploymentContractResponseDto
    {
        public int Id { get; set; }

        public DateOnly ContractDate { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }

        // last day of the three-month probation (Article 3)
        public DateOnly ProbationEndDate { get; set; }

        public int? JobApplicationId { get; set; }

        public EmploymentFirstPartyDto FirstParty { get; set; } = new();
        public EmploymentSecondPartyDto SecondParty { get; set; } = new();

        public int DailyWorkingHours { get; set; }
        public int WeeklyWorkingHours { get; set; }
        public bool CanTransferWorkplace { get; set; }

        public bool IsActive { get; set; }
    }
}