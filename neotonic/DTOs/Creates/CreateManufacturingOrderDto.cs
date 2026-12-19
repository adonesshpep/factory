using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class CreateManufacturingOrderDto
    {
        [Range(1, long.MaxValue)]
        public long? Number { get; set; }

        public DateTime? OrderDate { get; set; }

        [Required, MaxLength(200)]
        public string DepartmentName { get; set; } = string.Empty;

        [Required, Range(1, int.MaxValue)]
        public int ProductId { get; set; }
        [Range(1, int.MaxValue)]
        public int? ProtocolId { get; set; }

        [Required, Range(typeof(decimal), "0.001", "999999999999999")]
        public decimal QuantityToManufacture { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int FillingMaterialId { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int FillingMaterialUnits { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        [Required, MinLength(1)]
        public List<ManufacturingOrderMaterialLineInputDto> MaterialLines { get; set; } = new();
    }

    public class ManufacturingOrderMaterialLineInputDto
    {
        [Required, Range(1, int.MaxValue)]
        public int MaterialId { get; set; }

        [Required, Range(typeof(decimal), "0.001", "999999999999999")]
        public decimal Quantity { get; set; }
    }
}