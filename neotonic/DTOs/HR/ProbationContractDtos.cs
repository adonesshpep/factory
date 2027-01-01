using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    // Identity block of one party of the contract
    public class ContractPartyDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FatherName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? MotherName { get; set; }

        // "يحمل البطاقة الشخصية رقم"
        [Required, MaxLength(50)]
        public string NationalIdNumber { get; set; } = string.Empty;

        // "تولد"
        [MaxLength(150)]
        public string? BirthPlaceAndDate { get; set; }

        // "رقم الخانة"
        [MaxLength(50)]
        public string? RegistryNumber { get; set; }

        [MaxLength(250)]
        public string? PermanentAddress { get; set; }

        [MaxLength(30)]
        public string? PhoneNumber { get; set; }
    }

    // Used for both create and update
    public class SaveProbationContractDto
    {
        // Defaults to today when not sent
        public DateOnly? ContractDate { get; set; }

        // Defaults to the contract date when not sent
        public DateOnly? StartDate { get; set; }

        public int? JobApplicationId { get; set; }

        [Required]
        public ContractPartyDto FirstParty { get; set; } = new();

        [Required]
        public ContractPartyDto SecondParty { get; set; } = new();
    }

    public class ProbationContractResponseDto
    {
        public int Id { get; set; }

        public DateOnly ContractDate { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public int ProbationMonths { get; set; }

        public int? JobApplicationId { get; set; }

        public ContractPartyDto FirstParty { get; set; } = new();
        public ContractPartyDto SecondParty { get; set; } = new();

        public bool IsActive { get; set; }
    }
}