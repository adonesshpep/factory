using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateTechnicalWorkOrderDto
    {
        [Range(1, long.MaxValue)]
        public long? Number { get; set; }
        public DateTime? OrderDate { get; set; }
        [Range(1, int.MaxValue)] public int? DepartmentId { get; set; }
        [MaxLength(200)] public string? Location { get; set; }
        [EnumDataType(typeof(JobNatures))] public JobNatures? JobNature { get; set; }
        [EnumDataType(typeof(RepairNatures))] public RepairNatures? RepairNature { get; set; }
        [MaxLength(4000)] public string? RequiredJob { get; set; }
    }
}