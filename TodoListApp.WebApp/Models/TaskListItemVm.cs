namespace TodoListApp.WebApp.Models;

public sealed class TaskListItemVm
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateTime? DueUtc { get; init; }

    public bool IsCompleted { get; init; }

    public string? AssigneeUserId { get; init; }

    public DateTime CreatedUtc { get; init; }
}
