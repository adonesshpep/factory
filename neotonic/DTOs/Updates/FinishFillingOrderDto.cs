using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class FinishFillingOrderDto
    {
        // Optional — if omitted or empty, all packaging treated as unused (goes back to FillingAccepted).
        public List<PackagingUsageInputDto>? PackagingUsages { get; set; }
    }

    public class PackagingUsageInputDto
    {
        [Required, Range(1, int.MaxValue)] public int UomId { get; set; }
        [Required, Range(typeof(decimal), "0", "999999999999999")] public decimal UsedQuantity { get; set; }
    }
}