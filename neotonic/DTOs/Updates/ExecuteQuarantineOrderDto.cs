using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class ExecuteQuarantineOrderDto
    {
        [Required]
        public List<int> ScannedUomIds { get; set; } = new();
    }
}