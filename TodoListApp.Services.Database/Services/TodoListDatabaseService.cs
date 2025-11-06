using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TodoListApp.Services.Database.Data;
using TodoListApp.Services.Database.Entities;

namespace TodoListApp.Services.Database.Services;

public sealed class TodoListDatabaseService : ITodoListDatabaseService
{
    private const int MaxPageSize = 100;
    private readonly TodoListDbContext db;
    private readonly ILogger<TodoListDatabaseService> log;

    public TodoListDatabaseService(TodoListDbContext db, ILogger<TodoListDatabaseService> log)
    {
        this.db = db;
        this.log = log;
    }

    public async Task<(IReadOnlyList<TodoListEntity> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1)
        {
            pageSize = 20;
        }

        if (pageSize > MaxPageSize)
        {
            pageSize = MaxPageSize;
        }

        var q = this.db.TodoLists.AsNoTracking().OrderByDescending(x => x.Id);
        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<TodoListEntity?> GetByIdAsync(int id, CancellationToken ct) =>
        this.db.TodoLists.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    // EXISTING signature (kept). Owner is left null to avoid breaking current callers.
    public async Task<TodoListEntity> CreateAsync(string title, string? description, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        var e = new TodoListEntity
        {
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            OwnerUserId = null, // legacy path (set via overload in new code paths)
        };

        _ = this.db.Add(e);
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Created list {Id} (legacy owner=null)", e.Id);
        return e;
    }

    // NEW overload with owner
    public async Task<TodoListEntity> CreateAsync(string title, string? description, string ownerUserId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(ownerUserId))
        {
            throw new ArgumentException("Owner user id is required.", nameof(ownerUserId));
        }

        var e = new TodoListEntity
        {
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            OwnerUserId = ownerUserId.Trim(),
        };

        _ = this.db.Add(e);
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Created list {Id} (owner {Owner})", e.Id, ownerUserId);
        return e;
    }

    public async Task<bool> UpdateAsync(int id, string title, string? description, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        var e = await this.db.TodoLists.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null)
        {
            return false;
        }

        e.Title = title.Trim();
        e.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Updated list {Id}", id);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var e = await this.db.TodoLists.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null)
        {
            return false;
        }

        _ = this.db.Remove(e);
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Deleted list {Id}", id);
        return true;
    }

    // --------- NEW: Accessible lists (owned or shared) ---------
    public async Task<(IReadOnlyList<TodoListEntity> Items, int Total)> GetAccessiblePagedAsync(string userId, int page, int pageSize, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id required.", nameof(userId));
        }

        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1)
        {
            pageSize = 20;
        }

        if (pageSize > MaxPageSize)
        {
            pageSize = MaxPageSize;
        }

        var sharedIds = this.db.TodoListShares.AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => s.TodoListId);

        var q = this.db.TodoLists.AsNoTracking()
            .Where(l => l.OwnerUserId == userId || sharedIds.Contains(l.Id))
            .OrderByDescending(l => l.Id);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    // --------- NEW: Shares CRUD ---------
    public async Task<IReadOnlyList<TodoListShareEntity>> GetSharesAsync(int todoListId, CancellationToken ct)
    {
        return await this.db.TodoListShares
            .AsNoTracking()
            .Where(s => s.TodoListId == todoListId)
            .OrderBy(s => s.UserId)
            .ToListAsync(ct);
    }

    public Task<TodoListShareEntity?> GetShareByIdAsync(int shareId, CancellationToken ct) =>
        this.db.TodoListShares.AsNoTracking().FirstOrDefaultAsync(s => s.Id == shareId, ct);

    public async Task<TodoListShareEntity> AddOrUpdateShareAsync(int todoListId, string userId, TodoListShareRole role, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id required.", nameof(userId));
        }

        var existing = await this.db.TodoListShares.FirstOrDefaultAsync(s => s.TodoListId == todoListId && s.UserId == userId, ct);
        if (existing is null)
        {
            var e = new TodoListShareEntity
            {
                TodoListId = todoListId,
                UserId = userId.Trim(),
                Role = role,
                CreatedUtc = DateTime.UtcNow,
            };
            _ = this.db.TodoListShares.Add(e);
            _ = await this.db.SaveChangesAsync(ct);
            this.log.LogInformation("Share added list {ListId} -> {UserId} ({Role})", todoListId, userId, role);
            return e;
        }

        existing.Role = role;
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Share updated list {ListId} -> {UserId} ({Role})", todoListId, userId, role);
        return existing;
    }

    public async Task UpdateShareRoleAsync(int shareId, TodoListShareRole role, CancellationToken ct)
    {
        var e = await this.db.TodoListShares.FirstOrDefaultAsync(x => x.Id == shareId, ct);
        if (e is null)
        {
            return;
        }

        e.Role = role;
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Share role changed {ShareId} -> {Role}", shareId, role);
    }

    public async Task RemoveShareAsync(int shareId, CancellationToken ct)
    {
        var e = await this.db.TodoListShares.FirstOrDefaultAsync(x => x.Id == shareId, ct);
        if (e is null)
        {
            return;
        }

        _ = this.db.TodoListShares.Remove(e);
        _ = await this.db.SaveChangesAsync(ct);
        this.log.LogInformation("Share removed {ShareId}", shareId);
    }
}
