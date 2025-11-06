using TodoListApp.Services.Database.Entities;

namespace TodoListApp.Services.Database.Services;

public interface ITodoListDatabaseService
{
    // existing
    Task<(IReadOnlyList<TodoListEntity> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct);

    Task<TodoListEntity?> GetByIdAsync(int id, CancellationToken ct);

    Task<TodoListEntity> CreateAsync(string title, string? description, CancellationToken ct);

    Task<bool> UpdateAsync(int id, string title, string? description, CancellationToken ct);

    Task<bool> DeleteAsync(int id, CancellationToken ct);

    // NEW: overload for create with owner (non-breaking)
    Task<TodoListEntity> CreateAsync(string title, string? description, string ownerUserId, CancellationToken ct);

    // NEW: lists visible to a user (owned or shared)
    Task<(IReadOnlyList<TodoListEntity> Items, int Total)> GetAccessiblePagedAsync(string userId, int page, int pageSize, CancellationToken ct);

    // NEW: shares CRUD
    Task<IReadOnlyList<TodoListShareEntity>> GetSharesAsync(int todoListId, CancellationToken ct);

    Task<TodoListShareEntity?> GetShareByIdAsync(int shareId, CancellationToken ct);

    Task<TodoListShareEntity> AddOrUpdateShareAsync(int todoListId, string userId, TodoListShareRole role, CancellationToken ct);

    Task UpdateShareRoleAsync(int shareId, TodoListShareRole role, CancellationToken ct);

    Task RemoveShareAsync(int shareId, CancellationToken ct);
}
