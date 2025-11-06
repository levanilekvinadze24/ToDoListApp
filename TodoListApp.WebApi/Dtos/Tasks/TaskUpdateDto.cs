// PATH: TodoListApp.WebApi/Dtos/Tasks/TaskUpdateDto.cs
namespace TodoListApp.WebApi.Dtos.Tasks
{
    public sealed class TaskUpdateDto
    {
        public string Title { get; set; } = default!;

        public string? Description { get; set; }

        public DateTime? DueUtc { get; set; }

        public bool IsCompleted { get; set; }

        public string? AssigneeUserId { get; set; }
    }
}
