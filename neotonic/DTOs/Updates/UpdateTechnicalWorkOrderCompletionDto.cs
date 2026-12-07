using neotonic.DTOs.Creates;
using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateTechnicalWorkOrderCompletionDto
    {
        [Range(1, int.MaxValue)] public int? MachineId { get; set; }
        [EnumDataType(typeof(FixTypes))] public FixTypes? FixType { get; set; }
        [Range(1, int.MaxValue)] public int? TechnicianId { get; set; }
        [MaxLength(4000)] public string? RepairNotes { get; set; }

        // If sent (even empty), the list is replaced wholesale.
        public List<SparePartInputDto>? SpareParts { get; set; }
    }
}