using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // Employee file checklist (form HR/S08/F10)
    [Table("employee_file_checklists")]
    [Index(nameof(ReviewDate))]
    public class EmployeeFileChecklist
    {
        [Key]
        public int Id { get; set; }

        // "لدى مراجعة ملف الموظف": free text until the worker links are done
        [Required]
        [MaxLength(150)]
        [Column("employee_name")]
        public string EmployeeName { get; set; } = string.Empty;

        [Column("review_date")]
        public DateOnly ReviewDate { get; set; }

        // "يرجى استكمال الأوراق حتى موعد أقصاه"
        [Column("completion_deadline")]
        public DateOnly? CompletionDeadline { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public List<EmployeeFileChecklistItem> Items { get; set; } = new();
    }
}