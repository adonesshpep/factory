using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Creates
{
    public class StartManufacturingOrderDto
    {
        [MaxLength(1000)]
        public string? Notes { get; set; }
    }
}