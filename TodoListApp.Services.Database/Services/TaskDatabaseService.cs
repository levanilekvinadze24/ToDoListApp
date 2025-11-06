using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TodoListApp.Services.Database.Data;
using TodoListApp.Services.Database.Entities;

namespace TodoListApp.Services.Database.Services
{
    public sealed class TaskDatabaseService : ITaskDatabaseService
    {
        private const int MaxPageSize = 100;

        private readonly TodoListDbContext db;
        private readonly ILogger<TaskDatabaseService> log;

        public TaskDatabaseService(TodoListDbContext db, ILogger<TaskDatabaseService> log)
        {
            this.db = db;
            this.log = log;
        }

        // ---------- READ ----------
        public async Task<(IReadOnlyList<TaskEntity> Items, int Total)> GetByListPagedAsync(
            int todoListId, int page, int pageSize, CancellationToken ct)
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

            IQueryable<TaskEntity> q = this.db.Tasks
                .AsNoTracking()
                .Where(t => t.TodoListId == todoListId)
                .OrderByDescending(t => t.Id);

            int total = await q.CountAsync(ct).ConfigureAwait(false);

            List<TaskEntity> items = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return (items, total);
        }

        public Task<TaskEntity?> GetByIdAsync(int id, CancellationToken ct)
        {
            return this.db.Tasks
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id, ct);
        }

        public async Task<(IReadOnlyList<TaskEntity> Items, int Total)> GetAssignedPagedAsync(
            string assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy,
            bool desc,
            int page,
            int pageSize,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(assigneeUserId))
            {
                throw new ArgumentException("Assignee user id required.", nameof(assigneeUserId));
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

            IQueryable<TaskEntity> q = this.db.Tasks
                .AsNoTracking()
                .Where(t => t.AssigneeUserId == assigneeUserId);

            if (isCompleted is not null)
            {
                q = q.Where(t => t.IsCompleted == isCompleted);
            }

            if (dueBefore is not null)
            {
                q = q.Where(t => t.DueUtc != null && t.DueUtc <= dueBefore);
            }

            if (dueAfter is not null)
            {
                q = q.Where(t => t.DueUtc != null && t.DueUtc >= dueAfter);
            }

            string key = (sortBy ?? "dueUtc").Trim().ToLowerInvariant();
            q = key switch
            {
                "title" => desc ? q.OrderByDescending(t => t.Title) : q.OrderBy(t => t.Title),
                "createdutc" => desc ? q.OrderByDescending(t => t.CreatedUtc) : q.OrderBy(t => t.CreatedUtc),
                _ => desc ? q.OrderByDescending(t => t.DueUtc) : q.OrderBy(t => t.DueUtc),
            };

            int total = await q.CountAsync(ct).ConfigureAwait(false);

            List<TaskEntity> items = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct)
                .ConfigureAwait(false);

            return (items, total);
        }

        // ---------- CREATE ----------

        // Overload without assignee (შენარჩუნებულია, თუ სადმე მოგიძახია)
        public async Task<TaskEntity> CreateAsync(
            int todoListId, string title, string? description, DateTime? dueUtc, CancellationToken ct)
        {
            return await this.CreateAsync(todoListId, title, description, dueUtc, null, ct);
        }

        public async Task<TaskEntity> CreateAsync(
            int todoListId,
            string title,
            string? description,
            DateTime? dueUtc,
            string? assigneeUserId,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Title required.", nameof(title));
            }

            bool listExists = await this.db.TodoLists.AnyAsync(l => l.Id == todoListId, ct).ConfigureAwait(false);
            if (!listExists)
            {
                // Controller დაიჭერს და 404-ს დააბრუნებს
                throw new InvalidOperationException("TodoList not found.");
            }

            var e = new TaskEntity
            {
                TodoListId = todoListId,
                Title = title.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                DueUtc = dueUtc,
                IsCompleted = false,
                AssigneeUserId = string.IsNullOrWhiteSpace(assigneeUserId) ? null : assigneeUserId.Trim(),
            };

            try
            {
                _ = this.db.Tasks.Add(e);
                _ = await this.db.SaveChangesAsync(ct).ConfigureAwait(false);

                this.log.LogInformation("Task created {Id} in list {ListId} (assignee={Assignee})",
                    e.Id, todoListId, e.AssigneeUserId ?? "none");

                return e;
            }
            catch (DbUpdateException ex)
            {
                this.log.LogError(ex, "CreateAsync failed (DbUpdateException). listId={ListId}", todoListId);
                throw;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- UPDATE ----------

        // Overload without assignee (შენარჩუნებულია)
        public async Task<bool> UpdateAsync(
            int id, string title, string? description, DateTime? dueUtc, bool isCompleted, CancellationToken ct)
        {
            return await this.UpdateAsync(id, title, description, dueUtc, isCompleted, null, ct);
        }

        public async Task<bool> UpdateAsync(
            int id,
            string title,
            string? description,
            DateTime? dueUtc,
            bool isCompleted,
            string? assigneeUserId,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Title required.", nameof(title));
            }

            TaskEntity? e = await this.db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);
            if (e is null)
            {
                return false;
            }

            e.Title = title.Trim();
            e.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            e.DueUtc = dueUtc;
            e.IsCompleted = isCompleted;
            e.AssigneeUserId = string.IsNullOrWhiteSpace(assigneeUserId) ? null : assigneeUserId.Trim();

            try
            {
                _ = await this.db.SaveChangesAsync(ct).ConfigureAwait(false);
                this.log.LogInformation("Task updated {Id} (assignee={Assignee})", id, e.AssigneeUserId ?? "none");
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                this.log.LogWarning(ex, "Update concurrency conflict. id={Id}", id);
                return false;
            }
            catch (DbUpdateException ex)
            {
                this.log.LogError(ex, "UpdateAsync failed (DbUpdateException). id={Id}", id);
                throw;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- PATCH ----------
        public async Task<bool> SetCompletedAsync(int id, bool isCompleted, CancellationToken ct)
        {
            TaskEntity? e = await this.db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);
            if (e is null)
            {
                return false;
            }

            e.IsCompleted = isCompleted;

            try
            {
                _ = await this.db.SaveChangesAsync(ct).ConfigureAwait(false);
                this.log.LogInformation("Task status changed {Id} -> {IsCompleted}", id, isCompleted);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        public async Task<bool> SetAssigneeAsync(int id, string? assigneeUserId, CancellationToken ct)
        {
            TaskEntity? e = await this.db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);
            if (e is null)
            {
                return false;
            }

            e.AssigneeUserId = string.IsNullOrWhiteSpace(assigneeUserId) ? null : assigneeUserId.Trim();

            try
            {
                _ = await this.db.SaveChangesAsync(ct).ConfigureAwait(false);
                this.log.LogInformation("Task assignee changed {Id} -> {Assignee}", id, e.AssigneeUserId ?? "none");
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- DELETE ----------
        public async Task<bool> DeleteAsync(int id, CancellationToken ct)
        {
            TaskEntity? e = await this.db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct).ConfigureAwait(false);
            if (e is null)
            {
                return false;
            }

            _ = this.db.Tasks.Remove(e);

            try
            {
                _ = await this.db.SaveChangesAsync(ct).ConfigureAwait(false);
                this.log.LogInformation("Task deleted {Id}", id);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }
    }
}
