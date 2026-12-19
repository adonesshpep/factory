using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models
{
    [Table("filling_order_additional_materials")]
    [Index(nameof(FillingOrderId), nameof(MaterialId), IsUnique = true,
           Name = "ix_filling_order_additional_materials_order_material")]
    public class FillingOrderAdditionalMaterial
    {
        [Key] public int Id { get; set; }

        public int FillingOrderId { get; set; }
        [ForeignKey(nameof(FillingOrderId))] public FillingOrder FillingOrder { get; set; } = null!;

        public int MaterialId { get; set; }
        [ForeignKey(nameof(MaterialId))] public Material Material { get; set; } = null!;
    }
}