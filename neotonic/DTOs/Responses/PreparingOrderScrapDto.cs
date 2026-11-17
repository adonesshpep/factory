namespace neotonic.DTOs.Responses
{
    public class PreparingOrderScrapDto
    {
        public int UomId { get; set; }
        public string UomBarcode { get; set; } = string.Empty;

        public int? ParentUomId { get; set; }
        public string? ParentUomBarcode { get; set; }

        public decimal Quantity { get; set; }

        public int StepLocationId { get; set; }
        public string StepLocationCode { get; set; } = string.Empty;
        public string StepLocationNameEn { get; set; } = string.Empty;
        public string StepLocationNameAr { get; set; } = string.Empty;
      
        public DateTime CreatedAt { get; set; }
    }
}