using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class ManufacturingOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        public int ProductId { get; set; }
        public string ProductNumber { get; set; } = string.Empty;
        public string ProductNameEn { get; set; } = string.Empty;
        public string ProductNameAr { get; set; } = string.Empty;
        public int? ProtocolId { get; set; }
        public string Lot { get; set; } = string.Empty;
        public decimal QuantityToManufacture { get; set; }
        public List<ProducedProductDto> ProducedProducts { get; set; } = new();
        public int FillingMaterialId { get; set; }
        public string FillingMaterialNumber { get; set; } = string.Empty;
        public string FillingMaterialNameEn { get; set; } = string.Empty;
        public string FillingMaterialNameAr { get; set; } = string.Empty;
        public int FillingMaterialUnits { get; set; }

        public ManufacturingOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;

        public string? Notes { get; set; }
        public bool IsActive { get; set; }
        public List<ReleaseOrderResponseDto> ReleaseOrders { get; set; } = new();
        public List<ManufacturingOrderMaterialLineResponseDto> MaterialLines { get; set; } = new();
    }

    public class ManufacturingOrderMaterialLineResponseDto
    {
        public int Id { get; set; }
        public int MaterialId { get; set; }
        public string MaterialNumber { get; set; } = string.Empty;
        public string MaterialNameEn { get; set; } = string.Empty;
        public string MaterialNameAr { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
    }

    public class MaterialAvailabilityDto
    {
        public int MaterialId { get; set; }
        public string MaterialNumber { get; set; } = string.Empty;
        public string MaterialNameEn { get; set; } = string.Empty;
        public string MaterialNameAr { get; set; } = string.Empty;
        public decimal AvailableQuantity { get; set; }
    }
}