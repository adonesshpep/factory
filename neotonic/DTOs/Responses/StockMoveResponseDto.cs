using neotonic.Models;

namespace neotonic.DTOs.Responses
{
    public class StockMoveResponseDto
    {
        public int Id { get; set; }
        public int UomId { get; set; }
        public string UomBarcode { get; set; } = string.Empty;
        public decimal Quantity { get; set; }

        public int FromLocationId { get; set; }
        public string FromLocationCode { get; set; } = string.Empty;
        public string FromLocationNameEn { get; set; } = string.Empty;
        public string FromLocationNameAr { get; set; } = string.Empty;

        public int ToLocationId { get; set; }
        public string ToLocationCode { get; set; } = string.Empty;
        public string ToLocationNameEn { get; set; } = string.Empty;
        public string ToLocationNameAr { get; set; } = string.Empty;

        public int? FromShelfId { get; set; }
        public string? FromShelfLabel { get; set; }
        public int? ToShelfId { get; set; }
        public string? ToShelfLabel { get; set; }

        public StockMoveTypes MoveType { get; set; }
        public string MoveTypeNameEn { get; set; } = string.Empty;
        public string MoveTypeNameAr { get; set; } = string.Empty;

        public StockMoveSources SourceType { get; set; }
        public string SourceTypeNameEn { get; set; } = string.Empty;
        public string SourceTypeNameAr { get; set; } = string.Empty;
        public int? SourceId { get; set; }

        public string? Reason { get; set; }
        public DateTime MoveDate { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string? UserEmail { get; set; }
    }
}