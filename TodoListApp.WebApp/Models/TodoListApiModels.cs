namespace TodoListApp.WebApp.Models;

// === API DTOs for TodoLists ===
public sealed record TodoListWebApiModel(
    int id,
    string title,
    string? description,
    DateTime createdUtc);

public sealed record PagedResult<T>(
    IReadOnlyList<T> items, int total, int page, int pageSize);

public sealed record CreateTodoListRequest(string title, string? description);
public sealed record UpdateTodoListRequest(string title, string? description);
