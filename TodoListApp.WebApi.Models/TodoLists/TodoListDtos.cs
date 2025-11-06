namespace TodoListApp.WebApi.Models.TodoLists;
public sealed record TodoListDto(int id, string title, string? description, DateTime createdUtc);
public sealed record CreateTodoListRequest(string title, string? description);
public sealed record UpdateTodoListRequest(string title, string? description);
public sealed record PagedResult<T>(IReadOnlyList<T> items, int total, int page, int pageSize);
