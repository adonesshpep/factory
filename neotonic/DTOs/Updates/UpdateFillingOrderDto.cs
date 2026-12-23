using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateFillingOrderDto
    {
        public DateTime? OrderDate { get; set; }
        [MaxLength(200)] public string? DepartmentName { get; set; }
        [Range(1, int.MaxValue)] public int? Split { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        public List<int>? AdditionalMaterialIds { get; set; }
    }
}