using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Annual employment contract (form HR/S08/F11, labor law no. 17 of 2010)
    [Table("employment_contracts")]
    [Index(nameof(SecondPartyNationalNumber))]
    [Index(nameof(StartDate))]
    public class EmploymentContract
    {
        // Article 3: the first three months are a probation period
        public const int ProbationMonths = 3;

        // Article 5 limits
        public const int MaxDailyHours = 9;
        public const int MaxWeeklyHours = 48;

        [Key]
        public int Id { get; set; }

        // "بتاريخ" / "حرر في"
        [Column("contract_date")]
        public DateOnly ContractDate { get; set; }

        // Article 2: the contract starts and ends on
        [Column("start_date")]
        public DateOnly StartDate { get; set; }

        [Column("end_date")]
        public DateOnly EndDate { get; set; }

        // the application the employee came from (optional)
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

        [Required]
        [MaxLength(150)]
        [Column("first_party_company_name")]
        public string FirstPartyCompanyName { get; set; } = string.Empty;

        // "الصادرة عن أمين السجل المدني في"
        [MaxLength(100)]
        [Column("first_party_id_issue_place")]
        public string? FirstPartyIdIssuePlace { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("first_party_national_number")]
        public string FirstPartyNationalNumber { get; set; } = string.Empty;

        // "عنوانه في معرض تنفيذ هذا العقد"
        [MaxLength(250)]
        [Column("first_party_address")]
        public string? FirstPartyAddress { get; set; }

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

        [MaxLength(60)]
        [Column("second_party_nationality")]
        public string? SecondPartyNationality { get; set; }

        [MaxLength(100)]
        [Column("second_party_id_issue_place")]
        public string? SecondPartyIdIssuePlace { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("second_party_national_number")]
        public string SecondPartyNationalNumber { get; set; } = string.Empty;

        [MaxLength(250)]
        [Column("second_party_address")]
        public string? SecondPartyAddress { get; set; }

        // ---- Article 5: actual working hours ----
        [Column("daily_working_hours")]
        public int DailyWorkingHours { get; set; }

        [Column("weekly_working_hours")]
        public int WeeklyWorkingHours { get; set; }

        // ---- Article 6: true = the first party may move the employee to another workplace ----
        [Column("can_transfer_workplace")]
        public bool CanTransferWorkplace { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;
    }
}