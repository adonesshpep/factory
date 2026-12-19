using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class FillDto
    {
        [Required, Range(1, int.MaxValue)]
        public int FillingMaterialUomId { get; set; }

        [Required, Range(typeof(decimal), "0.001", "999999999999999")]
        public decimal ProductWeight { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int WorkerId { get; set; }
    }
}