using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_orders")]
    [Index(nameof(Number), IsUnique = true, Name = "ix_filling_orders_number")]
    public class FillingOrder
    {
        [Key] public int Id { get; set; }

        [Column("number")] public long Number { get; set; }
        [Column("order_date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        [Required, MaxLength(200)]
        [Column("department_name")] public string DepartmentName { get; set; } = string.Empty;

        public int SellableProductId { get; set; }
        [ForeignKey(nameof(SellableProductId))] public Product SellableProduct { get; set; } = null!;

        public int FillingMaterialId { get; set; }
        [ForeignKey(nameof(FillingMaterialId))] public Material FillingMaterial { get; set; } = null!;

        [Column("filling_material_units")] public int FillingMaterialUnits { get; set; }

        [Column("split")] public int Split { get; set; }

        [Column("status")] public FillingOrderStatuses Status { get; set; } = FillingOrderStatuses.New;

        [MaxLength(1000)]
        [Column("notes")] public string? Notes { get; set; }

        [Column("is_active")] public bool IsActive { get; set; } = true;

        public ICollection<FillingOrderAdditionalMaterial> AdditionalMaterials { get; set; } = new List<FillingOrderAdditionalMaterial>();
        public ICollection<ReleaseOrder> ReleaseOrders { get; set; } = new List<ReleaseOrder>();
        public ICollection<FillingOrderFill> Fills { get; set; } = new List<FillingOrderFill>();
        public ICollection<FillingOrderScrap> Scraps { get; set; } = new List<FillingOrderScrap>();
        public ICollection<FillingOrderPackagingMaterial> PackagingMaterials { get; set; }
    = new List<FillingOrderPackagingMaterial>();
    }
}