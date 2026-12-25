public class ProducedProductDto
{
    public int UomId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public long Number { get; set; }
    public int ProductId { get; set; }
    public string ProductNumber { get; set; } = string.Empty;
    public string ProductNameEn { get; set; } = string.Empty;
    public string ProductNameAr { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string? Lot { get; set; }
    public int LocationId { get; set; }
    public string LocationCode { get; set; } = string.Empty;
}