using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateTechnicalWorkOrderDto
    {
        [Range(1, long.MaxValue)]
        public long? Number { get; set; }
        public DateTime? OrderDate { get; set; }

        [Required, Range(1, int.MaxValue)] public int DepartmentId { get; set; }

        [Required, MaxLength(200)] public string Location { get; set; } = string.Empty;

        [Required, EnumDataType(typeof(JobNatures))] public JobNatures? JobNature { get; set; }
        [Required, EnumDataType(typeof(RepairNatures))] public RepairNatures? RepairNature { get; set; }

        [Required, MaxLength(4000)] public string RequiredJob { get; set; } = string.Empty;
    }
}