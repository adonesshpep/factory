using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class ExecuteAcceptingOrderDto
    {
        [Required]
        public List<int> ScannedUomIds { get; set; } = new();
    }
}