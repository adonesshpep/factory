using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class GetFillingDto
    {
        [Required, Range(1, int.MaxValue)]
        public int FillingMaterialId { get; set; }

        [Required, MinLength(1)]
        public List<GetFillingLineInputDto> Lines { get; set; } = new();
    }

    public class GetFillingLineInputDto
    {
        [Required, Range(1, int.MaxValue)]
        public int UomId { get; set; }

        [Required, Range(typeof(decimal), "0.001", "999999999999999")]
        public decimal Quantity { get; set; }
    }
}