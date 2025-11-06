namespace TodoListApp.WebApi.Models.TodoLists.Tasks;

public sealed record TaskDto
{
    public int Id { get; init; }
    public int TodoListId { get; init; }
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public DateTime? DueUtc { get; init; }
    public bool IsCompleted { get; init; }

    // NEW
    public string? AssigneeUserId { get; init; }

    // optional convenience for UI
    public bool IsOverdue => this.DueUtc.HasValue && this.DueUtc.Value < DateTime.UtcNow && !this.IsCompleted;
}

public sealed record CreateTaskRequest
{
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public DateTime? DueUtc { get; init; }

    // NEW
    public string? AssigneeUserId { get; init; }
}

public sealed record UpdateTaskRequest
{
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public DateTime? DueUtc { get; init; }
    public bool IsCompleted { get; init; }

    // NEW
    public string? AssigneeUserId { get; init; }
}

public sealed record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}
