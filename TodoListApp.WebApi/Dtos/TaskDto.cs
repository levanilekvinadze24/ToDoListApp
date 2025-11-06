// PATH: TodoListApp.WebApi/Dtos/TaskDto.cs
namespace TodoListApp.WebApi.Dtos
{
    public sealed class TaskDto
    {
        public int Id { get; set; }

        public int TodoListId { get; set; } // <— unified name

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsCompleted { get; set; }

        public DateTime CreatedUtc { get; set; }

        public DateTime? DueUtc { get; set; }

        public string? AssigneeUserId { get; set; }

        public string? AssigneeUserName { get; set; }
    }
}
