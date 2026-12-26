using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class FillingOrderResponseDto
    {
        public int Id { get; set; }
        public long Number { get; set; }
        public DateTime OrderDate { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        public int SellableProductId { get; set; }
        public string SellableProductNumber { get; set; } = string.Empty;
        public string SellableProductNameEn { get; set; } = string.Empty;
        public string SellableProductNameAr { get; set; } = string.Empty;
        public decimal SellableProductWeight { get; set; }
        public int? SourceProductId { get; set; }
        public string? SourceProductNameEn { get; set; }
        public string? SourceProductNameAr { get; set; }

        public int FillingMaterialId { get; set; }
        public string FillingMaterialNumber { get; set; } = string.Empty;
        public string FillingMaterialNameEn { get; set; } = string.Empty;
        public string FillingMaterialNameAr { get; set; } = string.Empty;
        public int FillingMaterialUnits { get; set; }

        public List<PackagingMaterialResponseDto> PackagingMaterials { get; set; } = new();
        public int Split { get; set; }
        public FillingOrderStatuses Status { get; set; }
        public string StatusNameEn { get; set; } = string.Empty;
        public string StatusNameAr { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public bool IsActive { get; set; }

        public List<FillingOrderAdditionalMaterialResponseDto> AdditionalMaterials { get; set; } = new();
        public List<ReleaseOrderResponseDto> ReleaseOrders { get; set; } = new();
        public List<FillingOrderFillResponseDto> Fills { get; set; } = new();
        public List<FillingOrderScrapResponseDto> Scraps { get; set; } = new();
    }

    public class FillingOrderAdditionalMaterialResponseDto
    {
        public int MaterialId { get; set; }
        public string MaterialNumber { get; set; } = string.Empty;
        public string MaterialNameEn { get; set; } = string.Empty;
        public string MaterialNameAr { get; set; } = string.Empty;
    }

    public class FillingOrderFillResponseDto
    {
        public int Id { get; set; }
        public int BigUomId { get; set; }
        public string BigUomBarcode { get; set; } = string.Empty;
        public int FillingMaterialUomId { get; set; }
        public string FillingMaterialUomBarcode { get; set; } = string.Empty;
        public decimal WeightConsumed { get; set; }
        public int UnitsInPack { get; set; }
        public int? OutputUomId { get; set; }
        public string? OutputUomBarcode { get; set; }
        public string? OutputUomLot { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class FillingOrderScrapResponseDto
    {
        public int Id { get; set; }
        public int FillingMaterialUomId { get; set; }
        public string FillingMaterialUomBarcode { get; set; } = string.Empty;
        public int Units { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class PackagingMaterialResponseDto
    {
        public int MaterialId { get; set; }
        public string MaterialNumber { get; set; } = string.Empty;
        public string MaterialNameEn { get; set; } = string.Empty;
        public string MaterialNameAr { get; set; } = string.Empty;
        public List<PackagingUomResponseDto> Uoms { get; set; } = new();
    }

    public class PackagingUomResponseDto
    {
        public int UomId { get; set; }
        public string UomBarcode { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
    }
}