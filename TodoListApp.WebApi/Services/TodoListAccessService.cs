using TodoListApp.Services.Database.Entities;
using TodoListApp.Services.Database.Services;

namespace TodoListApp.WebApi.Services
{
    /// <summary>
    /// Centralized authorization helpers for list & task access.
    /// - Owner   => full access, can manage shares.
    /// - Editor  => edit tasks in the list.
    /// - Viewer  => read-only for the list.
    /// </summary>
    public interface ITodoListAccessService
    {
        Task<bool> CanViewAsync(int listId, string userId, CancellationToken ct = default);

        Task<bool> CanEditAsync(int listId, string userId, CancellationToken ct = default);

        Task<bool> IsOwnerAsync(int listId, string userId, CancellationToken ct = default);

        // convenience
        Task<bool> CanManageSharesAsync(int listId, string userId, CancellationToken ct = default); // == IsOwner

        Task<bool> IsOwnerOrEditorAsync(int listId, string userId, CancellationToken ct = default);

        // task-scoped checks (resolve listId internally)
        Task<int?> GetListIdForTaskAsync(int taskId, CancellationToken ct = default);

        Task<bool> CanViewTaskAsync(int taskId, string userId, CancellationToken ct = default);

        Task<bool> CanEditTaskAsync(int taskId, string userId, CancellationToken ct = default);
    }

    public sealed class TodoListAccessService : ITodoListAccessService
    {
        private readonly ITodoListDatabaseService lists;
        private readonly ITaskDatabaseService tasks;

        public TodoListAccessService(ITodoListDatabaseService lists, ITaskDatabaseService tasks)
        {
            this.lists = lists ?? throw new ArgumentNullException(nameof(lists));
            this.tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
        }

        public async Task<bool> CanViewAsync(int listId, string userId, CancellationToken ct = default)
        {
            if (listId <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var list = await this.lists.GetByIdAsync(listId, ct);
            if (list is null)
            {
                return false;
            }

            if (string.Equals(list.OwnerUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var shares = await this.lists.GetSharesAsync(listId, ct) ?? Array.Empty<TodoListShareEntity>();
            return shares.Any(s => string.Equals(s.UserId, userId, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<bool> CanEditAsync(int listId, string userId, CancellationToken ct = default)
        {
            if (listId <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var list = await this.lists.GetByIdAsync(listId, ct);
            if (list is null)
            {
                return false;
            }

            if (string.Equals(list.OwnerUserId, userId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var shares = await this.lists.GetSharesAsync(listId, ct) ?? Array.Empty<TodoListShareEntity>();
            return shares.Any(s =>
                string.Equals(s.UserId, userId, StringComparison.OrdinalIgnoreCase) &&
                s.Role == TodoListShareRole.Editor);
        }

        public async Task<bool> IsOwnerAsync(int listId, string userId, CancellationToken ct = default)
        {
            if (listId <= 0 || string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var list = await this.lists.GetByIdAsync(listId, ct);
            return list?.OwnerUserId != null &&
                   string.Equals(list.OwnerUserId, userId, StringComparison.OrdinalIgnoreCase);
        }

        public Task<bool> CanManageSharesAsync(int listId, string userId, CancellationToken ct = default) =>
            this.IsOwnerAsync(listId, userId, ct);

        public async Task<bool> IsOwnerOrEditorAsync(int listId, string userId, CancellationToken ct = default)
        {
            if (await this.IsOwnerAsync(listId, userId, ct))
            {
                return true;
            }

            var shares = await this.lists.GetSharesAsync(listId, ct) ?? Array.Empty<TodoListShareEntity>();
            return shares.Any(s =>
                string.Equals(s.UserId, userId, StringComparison.OrdinalIgnoreCase) &&
                s.Role == TodoListShareRole.Editor);
        }

        public async Task<int?> GetListIdForTaskAsync(int taskId, CancellationToken ct = default)
        {
            if (taskId <= 0)
            {
                return null;
            }

            var t = await this.tasks.GetByIdAsync(taskId, ct);
            return t?.TodoListId;
        }

        public async Task<bool> CanViewTaskAsync(int taskId, string userId, CancellationToken ct = default)
        {
            var listId = await this.GetListIdForTaskAsync(taskId, ct);
            return listId.HasValue && await this.CanViewAsync(listId.Value, userId, ct);
        }

        public async Task<bool> CanEditTaskAsync(int taskId, string userId, CancellationToken ct = default)
        {
            var listId = await this.GetListIdForTaskAsync(taskId, ct);
            return listId.HasValue && await this.CanEditAsync(listId.Value, userId, ct);
        }
    }
}
