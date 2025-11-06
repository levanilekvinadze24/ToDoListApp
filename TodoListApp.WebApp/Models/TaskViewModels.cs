using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApp.Models
{
    // === MVC ViewModels for Tasks ===
    public sealed class TaskCreateVm
    {
        [Required]
        public int TodoListId { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        public DateTime? DueUtc { get; set; }

        public string? AssigneeUserId { get; set; }
    }
}
