namespace neotonic.DTOs.Responses
{
    public class ReturnableLineDto
    {
        public int UomId { get; set; }
        public string UomBarcode { get; set; } = string.Empty;
        public decimal BoxQuantity { get; set; }       // current qty at Sold — max returnable
        public decimal SoldLineQuantity { get; set; }  // what was originally sold on this line
        public int LocationId { get; set; }            // should be 905 (Sold)
        public string LocationCode { get; set; } = string.Empty;
    }
}