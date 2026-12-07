using neotonic.DTOs.Creates;
using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class FinishTechnicalWorkOrderDto
    {
        [Required, Range(1, int.MaxValue)] public int? MachineId { get; set; }
        [Required, EnumDataType(typeof(FixTypes))] public FixTypes? FixType { get; set; }
        [Required, Range(1, int.MaxValue)] public int? TechnicianId { get; set; }
        [Required, MaxLength(4000)] public string RepairNotes { get; set; } = string.Empty;

        [Required, MinLength(1)]
        public List<SparePartInputDto> SpareParts { get; set; } = new();
    }
}