namespace neotonic.DTOs.Responses
{
    public class FillingReportResponseDto
    {
        public int Id { get; set; }
        public int ManufacturingOrderId { get; set; }
        public decimal RemainingProductWeight { get; set; }
        public decimal RemainingImpurityWeight { get; set; }
        public decimal RemainingSedimentaryWeight { get; set; }
        public int WorkerId { get; set; }
        public string? Notes { get; set; }
        public bool IsFilled { get; set; }
        public List<FillingReportLineResponseDto> Lines { get; set; } = new();
    }

    public class FillingReportLineResponseDto
    {
        public int Id { get; set; }
        public int FillingMaterialUomId { get; set; }
        public string FillingMaterialUomBarcode { get; set; } = string.Empty;
        public int? ProductUomId { get; set; }
        public string? ProductUomBarcode { get; set; }
        public decimal ProductWeight { get; set; }
        public decimal ImpurityWeight { get; set; }
        public decimal SedimentaryWeight { get; set; }
    }
}