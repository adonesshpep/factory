using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class FillFillingOrderDto
    {
        [Required, Range(1, int.MaxValue)] public int BigUomId { get; set; }
        [Required, Range(1, int.MaxValue)] public int FillingMaterialUomId { get; set; }
    }
}