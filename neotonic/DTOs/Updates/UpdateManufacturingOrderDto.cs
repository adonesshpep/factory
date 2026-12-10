using neotonic.DTOs.Creates;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateManufacturingOrderDto
    {
        public DateTime? OrderDate { get; set; }

        [MaxLength(200)]
        public string? DepartmentName { get; set; }

        [Range(typeof(decimal), "0.001", "999999999999999")]
        public decimal? QuantityToManufacture { get; set; }

        [Range(1, int.MaxValue)]
        public int? FillingMaterialId { get; set; }

        [Range(1, int.MaxValue)]
        public int? FillingMaterialUnits { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        // null = unchanged; provided = full replace (same pattern as AnnualPlan.Details)
        public List<ManufacturingOrderMaterialLineInputDto>? MaterialLines { get; set; }
    }
}