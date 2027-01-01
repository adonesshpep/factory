using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // One line of the checklist: present or missing
    [Table("employee_file_checklist_items")]
    [Index(nameof(EmployeeFileChecklistId), nameof(ItemNumber), IsUnique = true)]
    public class EmployeeFileChecklistItem
    {
        [Key]
        public int Id { get; set; }

        [Column("employee_file_checklist_id")]
        public int EmployeeFileChecklistId { get; set; }
        public EmployeeFileChecklist EmployeeFileChecklist { get; set; } = null!;

        // the item texts live in FileChecklistItems (not in the DB)
        [Column("item_number")]
        public int ItemNumber { get; set; }

        // "موجود" / "غير موجود"
        [Column("is_present")]
        public bool IsPresent { get; set; }
    }
}