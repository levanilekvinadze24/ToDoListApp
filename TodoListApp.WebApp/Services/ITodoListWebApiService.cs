using TodoListApp.WebApp.Models;

namespace TodoListApp.WebApp.Services
{
    public interface ITodoListWebApiService
    {
        // არსებული
        Task<PagedResult<TodoListWebApiModel>> GetPagedAsync(int page, int pageSize, CancellationToken ct);

        Task<TodoListWebApiModel?> GetByIdAsync(int id, CancellationToken ct);

        Task<TodoListWebApiModel> CreateAsync(string title, string? description, CancellationToken ct);

        Task<bool> UpdateAsync(int id, string title, string? description, CancellationToken ct);

        Task<bool> DeleteAsync(int id, CancellationToken ct);

        // ახალი — მხოლოდ own+shared სიის მისაღებად
        Task<PagedResult<TodoListWebApiModel>> GetAccessiblePagedAsync(int page, int pageSize, CancellationToken ct);

        Task<bool> CanManageSharesAsync(int listId, CancellationToken ct = default);
    }
}
