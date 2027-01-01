using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // 3-month probationary contract (form HR/S08/F04)
    [Table("probation_contracts")]
    [Index(nameof(SecondPartyNationalId))]
    [Index(nameof(StartDate))]
    public class ProbationContract
    {
        public const int ProbationMonths = 3;

        [Key]
        public int Id { get; set; }

        // "التاريخ"
        [Column("contract_date")]
        public DateOnly ContractDate { get; set; }

        // first day of the probation (the contract date by default)
        [Column("start_date")]
        public DateOnly StartDate { get; set; }

        // last day of the probation: start + 3 months - 1 day
        [Column("end_date")]
        public DateOnly EndDate { get; set; }

        // the application the probationer came from (optional)
        [Column("job_application_id")]
        public int? JobApplicationId { get; set; }
        public JobApplication? JobApplication { get; set; }

        // ---- first party: the company, represented by the general manager ----
        [Required]
        [MaxLength(100)]
        [Column("first_party_name")]
        public string FirstPartyName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        [Column("first_party_father_name")]
        public string FirstPartyFatherName { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("first_party_mother_name")]
        public string? FirstPartyMotherName { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("first_party_national_id")]
        public string FirstPartyNationalId { get; set; } = string.Empty;

        [MaxLength(150)]
        [Column("first_party_birth")]
        public string? FirstPartyBirth { get; set; }

        [MaxLength(50)]
        [Column("first_party_registry_number")]
        public string? FirstPartyRegistryNumber { get; set; }

        [MaxLength(250)]
        [Column("first_party_address")]
        public string? FirstPartyAddress { get; set; }

        [MaxLength(30)]
        [Column("first_party_phone")]
        public string? FirstPartyPhone { get; set; }

        // ---- second party: the employee ----
        [Required]
        [MaxLength(100)]
        [Column("second_party_name")]
        public string SecondPartyName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        [Column("second_party_father_name")]
        public string SecondPartyFatherName { get; set; } = string.Empty;

        [MaxLength(100)]
        [Column("second_party_mother_name")]
        public string? SecondPartyMotherName { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("second_party_national_id")]
        public string SecondPartyNationalId { get; set; } = string.Empty;

        [MaxLength(150)]
        [Column("second_party_birth")]
        public string? SecondPartyBirth { get; set; }

        [MaxLength(50)]
        [Column("second_party_registry_number")]
        public string? SecondPartyRegistryNumber { get; set; }

        [MaxLength(250)]
        [Column("second_party_address")]
        public string? SecondPartyAddress { get; set; }

        [MaxLength(30)]
        [Column("second_party_phone")]
        public string? SecondPartyPhone { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}