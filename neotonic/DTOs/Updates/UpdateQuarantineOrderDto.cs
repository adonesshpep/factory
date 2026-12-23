using neotonic.DTOs.Creates;
using neotonic.Models;
using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.Updates
{
    public class UpdateQuarantineOrderDto
    {
        public DateTime? OrderDate { get; set; }
        [Range(1, int.MaxValue)] public int? InventoryId { get; set; }

        [EnumDataType(typeof(InventoryZones))]
        public InventoryZones? SourceZone { get; set; }

        [Range(1, int.MaxValue)] public int? CertificateId { get; set; }
        public bool ClearCertificate { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        public List<QuarantineOrderLineInputDto>? Lines { get; set; }
    }
}