using neotonic.DTOs.Creates;

namespace neotonic.DTOs.Updates
{
    public class UpdateCustomerReturnOrderDto
    {
        public DateTime? OrderDate { get; set; }
        public string? Notes { get; set; }
        public List<CustomerReturnLineInputDto>? Lines { get; set; }
    }
}