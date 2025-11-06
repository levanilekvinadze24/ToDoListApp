namespace TodoListApp.WebApp.Models;

// === API DTOs for Tasks (single source of truth) ===
public sealed record TaskWebApiModel(
    int id,
    int todoListId,
    string title,
    string? description,
    DateTime? dueUtc,
    bool isCompleted,
    string? assigneeUserId,
    DateTime createdUtc);

public sealed record TaskPagedResult(
    IReadOnlyList<TaskWebApiModel> items, int total, int page, int pageSize);

public sealed record CreateTaskRequest(
    string title, string? description, DateTime? dueUtc);

public sealed record UpdateTaskRequest(
    string title, string? description, DateTime? dueUtc, bool isCompleted);
