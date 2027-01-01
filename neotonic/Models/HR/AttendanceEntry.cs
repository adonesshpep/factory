using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace neotonic.Models.HR
{
    // One cell of the grid: one employee on one day
    [Table("attendance_entries")]
    [Index(nameof(AttendanceSheetId), nameof(WorkerId), nameof(EntryDate), IsUnique = true)]
    [Index(nameof(WorkerId), nameof(EntryDate))] // history of one employee across months
    public class AttendanceEntry
    {
        [Key]
        public int Id { get; set; }

        [Column("attendance_sheet_id")]
        public int AttendanceSheetId { get; set; }
        public AttendanceSheet AttendanceSheet { get; set; } = null!;

        [Column("worker_id")]
        public int WorkerId { get; set; }
        public Worker Worker { get; set; } = null!;

        [Column("entry_date")]
        public DateOnly EntryDate { get; set; }

        [Column("status")]
        public AttendanceStatus Status { get; set; }

        [Column("check_in")]
        public TimeOnly? CheckIn { get; set; }

        [Column("check_out")]
        public TimeOnly? CheckOut { get; set; }

        [MaxLength(500)]
        [Column("note")]
        public string? Note { get; set; }
    }
}