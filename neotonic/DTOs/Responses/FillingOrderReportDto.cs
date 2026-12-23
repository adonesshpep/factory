namespace neotonic.DTOs.Responses
{
    public class FillingOrderReportDto
    {
        public int FillingOrderId { get; set; }
        public long Number { get; set; }

        public int TotalPacks { get; set; }
        public int TotalSmallUnits { get; set; }
        public decimal TotalWeightConsumed { get; set; }

        public decimal TotalFillingUnitsUsed { get; set; }
        public decimal TotalFillingUnitsRemaining { get; set; }
        public int TotalFillingUnitsScrapped { get; set; }

        public List<FillingMaterialUsageDto> FillingMaterialsUsed { get; set; } = new();
        public List<BigUomUsageDto> BigUomUsage { get; set; } = new();
    }

    public class FillingMaterialUsageDto
    {
        public int MaterialId { get; set; }
        public string MaterialNumber { get; set; } = string.Empty;
        public string MaterialNameEn { get; set; } = string.Empty;
        public string MaterialNameAr { get; set; } = string.Empty;
        public decimal UnitsUsed { get; set; }
        public bool IsInitial { get; set; }
    }

    public class BigUomUsageDto
    {
        public int UomId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public decimal WeightConsumed { get; set; }
        public decimal WeightRemaining { get; set; }
        public int PacksProduced { get; set; }
    }
}