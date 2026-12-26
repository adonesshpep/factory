using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateFillingOrderDto
    {
        [Range(1, long.MaxValue)] public long? Number { get; set; }
        public DateTime? OrderDate { get; set; }

        [Required, MaxLength(200)] public string DepartmentName { get; set; } = string.Empty;

        [Required, Range(1, int.MaxValue)] public int SellableProductId { get; set; }

        [Required, Range(1, int.MaxValue)] public int FillingMaterialId { get; set; }
        [Required, Range(1, int.MaxValue)] public int FillingMaterialUnits { get; set; }

        [Required, Range(1, int.MaxValue)] public int Split { get; set; }

        [MaxLength(1000)] public string? Notes { get; set; }

        [Required, MinLength(1)]
        public List<int> BigUomIds { get; set; } = new();
        public List<PackagingMaterialInputDto>? PackagingMaterials { get; set; }

        [Required, MinLength(1)]
        public List<int> FillingMaterialUomIds { get; set; } = new();

        public List<int>? AdditionalMaterialIds { get; set; }
    }
}