using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class ExecuteMemoOutOrderDto
    {
        [Required]
        public List<int> ScannedUomIds { get; set; } = new();
    }
}