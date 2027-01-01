using System.ComponentModel.DataAnnotations;

namespace neotonic.DTOs.HR
{
    public class FileChecklistItemDto
    {
        public int ItemNumber { get; set; }
        public bool IsPresent { get; set; }
    }

    // Used for both create and update
    public class SaveEmployeeFileChecklistDto
    {
        [Required, MaxLength(150)]
        public string EmployeeName { get; set; } = string.Empty;

        // Defaults to today when not sent
        public DateOnly? ReviewDate { get; set; }

        // cleared automatically when every item is present
        public DateOnly? CompletionDeadline { get; set; }

        [Required]
        public List<FileChecklistItemDto> Items { get; set; } = new();
    }

    public class FileChecklistItemResponseDto
    {
        public int ItemNumber { get; set; }
        public string TextAr { get; set; } = string.Empty;
        public string TextEn { get; set; } = string.Empty;
        public bool IsPresent { get; set; }
    }

    public class EmployeeFileChecklistResponseDto
    {
        public int Id { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateOnly ReviewDate { get; set; }
        public DateOnly? CompletionDeadline { get; set; }

        public int PresentCount { get; set; }
        public int MissingCount { get; set; }

        // every item is present
        public bool IsComplete { get; set; }

        // something is missing and the deadline has passed
        public bool IsOverdue { get; set; }

        public bool IsActive { get; set; }

        public List<FileChecklistItemResponseDto> Items { get; set; } = new();
    }
}