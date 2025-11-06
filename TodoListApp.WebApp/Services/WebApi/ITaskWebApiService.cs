using TodoListApp.WebApp.Models;
using TasksModels = TodoListApp.WebApi.Models.TodoLists.Tasks;   // PagedResult<TaskDto>, TaskDto

namespace TodoListApp.WebApp.Services.WebApi
{
    public interface ITaskWebApiService
    {
        // EP2 — tasks by list (paging)
        Task<TasksModels.PagedResult<TasksModels.TaskDto>> GetByListPagedAsync(
            int listId,
            int page,
            int pageSize,
            CancellationToken ct = default);

        // Single task
        Task<TasksModels.TaskDto?> GetByIdAsync(int id, CancellationToken ct = default);

        // EP3 — assigned list (filter/sort/paging)
        Task<TaskPagedResult> GetAssignedPagedAsync(
            string assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy,
            bool desc,
            int page,
            int pageSize,
            CancellationToken ct = default);

        // EP3 — quick status change
        Task<bool> SetStatusAsync(int id, bool isCompleted, CancellationToken ct = default);

        // EP3 — reassign
        Task<bool> SetAssigneeAsync(int id, string? assigneeUserId, CancellationToken ct = default);

        // Create
        Task<TasksModels.TaskDto> CreateAsync(
            int listId,
            string title,
            string? description,
            DateTime? dueUtc,
            string? assigneeUserId,
            CancellationToken ct = default);

        // UPDATE (FULL) — NOTE: includes todoListId
        Task<bool> UpdateAsync(
            int id,
            string title,
            string? description,
            DateTime? dueUtc,
            bool isCompleted,
            string? assigneeUserId,
            int todoListId,
            CancellationToken ct = default);

        // Delete
        Task<bool> DeleteAsync(int id, CancellationToken ct = default);

        // EP4 — search tasks
        Task<TaskPagedResult> SearchTasksAsync(
            string? title,
            DateTime? createdAfter,
            DateTime? createdBefore,
            DateTime? dueAfter,
            DateTime? dueBefore,
            string? assigneeUserId,
            int page,
            int pageSize,
            CancellationToken ct = default);

        Task<IEnumerable<TagWebApiModel>> GetTagsByTaskAsync(int taskId, CancellationToken ct = default);

        Task AddTagAsync(int taskId, string tagName, CancellationToken ct = default);

        Task RemoveTagAsync(int taskId, int tagId, CancellationToken ct = default);

        Task<IEnumerable<TagWebApiModel>> GetAllTagsAsync(CancellationToken ct = default);

        Task<TaskPagedResult> GetTasksByTagPagedAsync(int tagId, int page, int pageSize, CancellationToken ct = default);

        Task<IEnumerable<CommentWebApiModel>> GetCommentsByTaskAsync(int taskId, CancellationToken ct = default);

        Task<int> AddCommentAsync(int taskId, string text, CancellationToken ct = default);

        Task<bool> UpdateCommentAsync(int taskId, int commentId, string text, CancellationToken ct = default);

        Task<bool> DeleteCommentAsync(int taskId, int commentId, CancellationToken ct = default);

        // NEW: permission probe to block Viewers on Edit
        Task<bool> CanEditAsync(int taskId, int todoListId, CancellationToken ct = default);

        Task<bool> CanCreateInListAsync(int listId, CancellationToken ct = default);
    }
}
