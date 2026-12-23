using System.ComponentModel.DataAnnotations;
using neotonic.DTOs.Creates;

namespace neotonic.DTOs.Updates
{
    public class UpdateMemoOutOrderDto
    {
        public DateTime? OrderDate { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        public List<MemoOutOrderLineInputDto>? Lines { get; set; }
    }
}