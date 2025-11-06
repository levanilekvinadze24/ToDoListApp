// PATH: TodoListApp.WebApi/Services/IUserLookupService.cs
using TodoListApp.WebApi.Identity;

namespace TodoListApp.WebApi.Services
{
    public interface IUserLookupService
    {
        Task<ApplicationUser?> FindByIdAsync(string id, CancellationToken ct = default);

        Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken ct = default);

        Task<ApplicationUser?> FindByUserNameAsync(string userName, CancellationToken ct = default);

        /// <summary>Search by Email/UserName substring (top 20).</summary>
        Task<IReadOnlyList<(string Id, string UserName, string Email)>> SearchAsync(string query, CancellationToken ct = default);

        /// <summary>Fast existence check by Identity user id.</summary>
        Task<bool> ExistsByIdAsync(string id, CancellationToken ct = default);

        // ---- Convenience lookups used by Sharing APIs/UI ----
        Task<string?> GetUserIdByEmailAsync(string email, CancellationToken ct = default);

        Task<string?> GetUserEmailByIdAsync(string userId, CancellationToken ct = default);

        Task<Dictionary<string, string>> GetUserEmailsByIdsAsync(IEnumerable<string> userIds, CancellationToken ct = default);
    }
}
