using neotonic.DTOs.Creates;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateAcceptingOrderDto
    {
        public DateTime? OrderDate { get; set; }
        [Range(1, int.MaxValue)] public int? InventoryId { get; set; }
        [Range(1, int.MaxValue)] public int? CertificateId { get; set; }
        public bool ClearCertificate { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        public List<AcceptingOrderLineInputDto>? Lines { get; set; }
    }
}