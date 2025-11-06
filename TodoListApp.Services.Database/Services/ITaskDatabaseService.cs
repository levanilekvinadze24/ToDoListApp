using TodoListApp.Services.Database.Entities;

namespace TodoListApp.Services.Database.Services
{
    public interface ITaskDatabaseService
    {
        // EP2 (არსებული)
        Task<(IReadOnlyList<TaskEntity> Items, int Total)> GetByListPagedAsync(
            int todoListId, int page, int pageSize, CancellationToken ct);

        Task<TaskEntity?> GetByIdAsync(int id, CancellationToken ct);

        Task<TaskEntity> CreateAsync(
            int todoListId, string title, string? description, DateTime? dueUtc, CancellationToken ct);

        Task<bool> UpdateAsync(
            int id, string title, string? description, DateTime? dueUtc, bool isCompleted, CancellationToken ct);

        Task<bool> DeleteAsync(int id, CancellationToken ct);

        // EP3 (Assigned) — ფილტრი/სორტი/პაგინგი
        Task<(IReadOnlyList<TaskEntity> Items, int Total)> GetAssignedPagedAsync(
            string assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy,    // "dueUtc" | "createdUtc" | "title"
            bool desc,
            int page,
            int pageSize,
            CancellationToken ct);

        // EP3 — სტატუსის სწრაფი შეცვლა
        Task<bool> SetCompletedAsync(int id, bool isCompleted, CancellationToken ct);

        // ==== NEW (Epic 4-ისთვის, ასაინით მუშაობა) ====

        // Create with assignee (ოვერლოდი — არსებულს არ უშლის)
        Task<TaskEntity> CreateAsync(
            int todoListId, string title, string? description, DateTime? dueUtc, string? assigneeUserId, CancellationToken ct);

        // Update with assignee (ოვერლოდი)
        Task<bool> UpdateAsync(
            int id, string title, string? description, DateTime? dueUtc, bool isCompleted, string? assigneeUserId, CancellationToken ct);

        // Quick assignee setter (PATCH-style)
        Task<bool> SetAssigneeAsync(int id, string? assigneeUserId, CancellationToken ct);
    }
}
