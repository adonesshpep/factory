using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class PackagingMaterialInputDto
    {
        [Required, Range(1, int.MaxValue)] public int MaterialId { get; set; }
        [Required, MinLength(1)] public List<PackagingUomInputDto> UomLines { get; set; } = new();
    }

    public class PackagingUomInputDto
    {
        [Required, Range(1, int.MaxValue)] public int UomId { get; set; }
        [Required, Range(typeof(decimal), "0.001", "999999999999999")] public decimal Quantity { get; set; }
    }
}