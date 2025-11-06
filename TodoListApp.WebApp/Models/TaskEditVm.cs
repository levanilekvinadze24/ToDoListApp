using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApp.Models
{
    // PATH: TodoListApp.WebApp/Models/TaskViewModels.cs
    public sealed class TaskEditVm
    {
        public int Id { get; set; }

        [Required]
        public int TodoListId { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime? DueUtc { get; set; }

        public bool IsCompleted { get; set; }

        public string? AssigneeUserId { get; set; }

        public IEnumerable<TagWebApiModel> Tags { get; set; } = Array.Empty<TagWebApiModel>();

        // Change internal set -> public set so MVC can set it when re-rendering
        public IEnumerable<CommentWebApiModel> Comments { get; set; } = Array.Empty<CommentWebApiModel>();
    }
}
